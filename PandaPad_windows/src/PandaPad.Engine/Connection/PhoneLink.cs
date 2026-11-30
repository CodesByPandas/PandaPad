using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace PandaPad.Engine.Connection;

/// <summary>Why a connection attempt did not end with the phone connected.</summary>
public enum ConnectFailure
{
    /// <summary>The user tapped "Deny" on the phone, or didn't answer in time.</summary>
    Denied,

    /// <summary>The phone is already connected to another PC.</summary>
    Busy,

    /// <summary>The phone speaks a different protocol version; one of the apps needs updating.</summary>
    Version,

    /// <summary>The phone could not be reached, or answered something unexpected.</summary>
    Unreachable,
}

public sealed record ConnectResult(PhoneInfo? Phone, ConnectFailure? Failure)
{
    public bool Connected => Failure is null;
}

/// <summary>
/// The PC side of one phone connection (docs/protocol.md): sends <c>hello</c>, waits for
/// <c>welcome</c> or <c>rejected</c>, then keeps the socket open until either side closes it.
/// </summary>
public sealed class PhoneLink : IAsyncDisposable
{
    public const int ProtocolVersion = 1;

    /// <summary>How long the user has to answer the "Allow this PC?" question on the phone.</summary>
    public static TimeSpan ApprovalTimeout { get; set; } = TimeSpan.FromSeconds(60);

    private readonly string _pcId;
    private readonly string _pcName;
    private ClientWebSocket? _socket;
    private CancellationTokenSource? _receiveStop;

    // A WebSocket allows one send at a time; layout updates can overlap.
    private readonly SemaphoreSlim _sendLock = new(1, 1);

    public PhoneLink(string pcId, string pcName)
    {
        _pcId = pcId;
        _pcName = pcName;
    }

    /// <summary>The connected phone, or null.</summary>
    public PhoneInfo? Phone { get; private set; }

    /// <summary>Raised on a background thread when an established connection ends, from either side.</summary>
    public event Action<PhoneInfo>? Disconnected;

    /// <summary>Raised on a background thread for each message from the connected phone (e.g. "tap").</summary>
    public event Action<JsonObject>? MessageReceived;

    public async Task<ConnectResult> ConnectAsync(PhoneInfo phone, CancellationToken cancel = default)
    {
        if (Phone is not null) throw new InvalidOperationException("Already connected; disconnect first.");

        if (await OpenSocketAsync(phone, cancel) is not var (socket, port))
            return new ConnectResult(null, ConnectFailure.Unreachable);
        phone = phone with { Port = port, FallbackPorts = [] };

        // From here the phone accepted the socket: a timeout means nobody answered on the phone.
        try
        {

            await SendAsync(socket, new JsonObject { ["type"] = "hello", ["id"] = _pcId, ["name"] = _pcName, ["v"] = ProtocolVersion }, cancel);

            using var approval = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            approval.CancelAfter(ApprovalTimeout);
            var reply = await ReceiveAsync(socket, approval.Token);

            switch (reply?["type"]?.GetValue<string>())
            {
                case "welcome":
                    var name = reply["name"]?.GetValue<string>() is { Length: > 0 } n ? n : phone.Name;
                    var connected = phone with { Name = name };
                    _socket = socket;
                    Phone = connected;
                    _receiveStop = new CancellationTokenSource();
                    _ = Task.Run(() => ReceiveLoopAsync(socket, connected, _receiveStop.Token));
                    return new ConnectResult(connected, null);

                case "rejected":
                    socket.Dispose();
                    return new ConnectResult(null, reply["reason"]?.GetValue<string>() switch
                    {
                        "busy" => ConnectFailure.Busy,
                        "version" => ConnectFailure.Version,
                        _ => ConnectFailure.Denied,
                    });

                default:
                    socket.Dispose();
                    return new ConnectResult(null, ConnectFailure.Unreachable);
            }
        }
        catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
        {
            // The user never answered the question on the phone.
            socket.Dispose();
            return new ConnectResult(null, ConnectFailure.Denied);
        }
        catch (Exception e) when (e is WebSocketException or IOException or JsonException or InvalidOperationException)
        {
            socket.Dispose();
            return new ConnectResult(null, ConnectFailure.Unreachable);
        }
    }

    /// <summary>
    /// Opens a WebSocket to the phone, trying each announced port in turn (see
    /// <see cref="PhoneInfo.FallbackPorts"/>). Null if none answers.
    /// </summary>
    private static async Task<(ClientWebSocket Socket, int Port)?> OpenSocketAsync(PhoneInfo phone, CancellationToken cancel)
    {
        foreach (var port in phone.AllPorts)
        {
            var socket = new ClientWebSocket();
            // Pings both ways: a phone that leaves the Wi-Fi is noticed within about 10 seconds.
            socket.Options.KeepAliveInterval = TimeSpan.FromSeconds(5);
            socket.Options.KeepAliveTimeout = TimeSpan.FromSeconds(10);
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
                timeout.CancelAfter(TimeSpan.FromSeconds(3));
                await socket.ConnectAsync(new UriBuilder("ws", phone.Host, port, "/").Uri, timeout.Token);
                return (socket, port);
            }
            // This port doesn't answer (or answers wrongly): try the next one, unless the caller gave up.
            catch (Exception e) when ((e is WebSocketException or IOException or OperationCanceledException) && !cancel.IsCancellationRequested)
            {
                socket.Dispose();
            }
        }
        cancel.ThrowIfCancellationRequested();
        return null;
    }

    /// <summary>
    /// Sends a JSON text message to the connected phone. False when not connected or the
    /// send failed (a failed send also ends the connection, through the receive loop).
    /// </summary>
    public async Task<bool> SendAsync(string json, CancellationToken cancel = default)
    {
        if (_socket is not { State: WebSocketState.Open } socket) return false;
        await _sendLock.WaitAsync(cancel);
        try
        {
            await socket.SendAsync(Encoding.UTF8.GetBytes(json), WebSocketMessageType.Text, endOfMessage: true, cancel);
            return true;
        }
        catch (Exception e) when (e is WebSocketException or IOException or ObjectDisposedException or OperationCanceledException)
        {
            return false;
        }
        finally
        {
            _sendLock.Release();
        }
    }

    public async Task DisconnectAsync()
    {
        var socket = _socket;
        if (socket is null) return;
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "bye", timeout.Token);
        }
        catch (Exception e) when (e is WebSocketException or OperationCanceledException or IOException)
        {
            // Already gone; the receive loop reports the disconnect either way.
        }
        _receiveStop?.Cancel();
    }

    private async Task ReceiveLoopAsync(ClientWebSocket socket, PhoneInfo phone, CancellationToken stop)
    {
        try
        {
            while (socket.State == WebSocketState.Open && !stop.IsCancellationRequested)
            {
                var message = await ReceiveAsync(socket, stop);
                if (message is not null) MessageReceived?.Invoke(message);
                else if (socket.State != WebSocketState.Open) break;
            }
        }
        catch (Exception)
        {
            // Closed, timed out (no pongs) or cancelled: all mean disconnected.
        }
        finally
        {
            socket.Dispose();
            if (ReferenceEquals(_socket, socket))
            {
                _socket = null;
                Phone = null;
                Disconnected?.Invoke(phone);
            }
        }
    }

    private static async Task SendAsync(ClientWebSocket socket, JsonObject message, CancellationToken cancel)
    {
        var bytes = Encoding.UTF8.GetBytes(message.ToJsonString());
        await socket.SendAsync(bytes, WebSocketMessageType.Text, endOfMessage: true, cancel);
    }

    /// <summary>Reads one text message as a JSON object; null when the socket closed instead.</summary>
    private static async Task<JsonObject?> ReceiveAsync(ClientWebSocket socket, CancellationToken cancel)
    {
        var buffer = new byte[8 * 1024];
        using var message = new MemoryStream();
        while (true)
        {
            var result = await socket.ReceiveAsync(buffer, cancel);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                if (socket.State == WebSocketState.CloseReceived)
                    await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, CancellationToken.None);
                return null;
            }
            message.Write(buffer, 0, result.Count);
            if (result.EndOfMessage) break;
        }
        return JsonNode.Parse(message.ToArray()) as JsonObject;
    }

    public async ValueTask DisposeAsync()
    {
        await DisconnectAsync();
        _receiveStop?.Dispose();
        _sendLock.Dispose();
    }
}
