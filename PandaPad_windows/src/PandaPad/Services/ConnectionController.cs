using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using PandaPad.Engine.Connection;
using PandaPad.Engine.Layout;

namespace PandaPad.Services;

/// <summary>A phone in the Devices list.</summary>
public sealed record PhoneItem(PhoneInfo Phone, bool IsConnected, bool CanConnect, int KeyCount)
{
    /// <summary>"6 keys set up" / "No keys yet": each phone has its own layout.</summary>
    public string KeysText => KeyCount == 0 ? Loc.Instance["NoKeysYet"] : string.Format(Loc.Instance["KeysSetUp"], KeyCount);

    public string Name => Phone.Name;
    public string Address => $"{Phone.Host}";
}

/// <summary>
/// Glue between the engine's discovery/connection and the UI: keeps the list of phones,
/// the connected phone and the status texts, all on the UI thread.
/// Reconnects to the last chosen phone when it appears, unless the user disconnected.
/// </summary>
public sealed class ConnectionController : INotifyPropertyChanged, IAsyncDisposable
{
    private readonly AppSettings _settings;
    private readonly Func<string, PadLayout> _layoutFor;
    private readonly Func<string, int> _keyCountOf;
    private readonly Func<bool> _isPro;
    private readonly Func<PadLayout, int?> _appLayerOf;
    private readonly PhoneDiscovery _discovery = new();
    private readonly PhoneLink _link;

    /// <summary>
    /// After a phone ends the connection itself, don't reconnect to it at once (that would undo
    /// the user's "Disconnect" on the phone). Cleared when that phone drops off the network.
    /// </summary>
    private string? _holdOffPhoneId;

    private PhoneInfo? _connecting;
    private (ConnectFailure Failure, string PhoneName)? _lastError;
    private bool _searched;

    /// <param name="layoutFor">The layout of a phone (by id), sent to it as soon as it connects.</param>
    /// <param name="keyCountOf">How many keys a phone (by id) has set up, for the Devices list.</param>
    /// <param name="isPro">Whether Pro is unlocked: app layers and keys on every layer are sent only then.</param>
    /// <param name="appLayerOf">The app layer the phone should show for the app in front right now, or null.</param>
    public ConnectionController(AppSettings settings, Func<string, PadLayout> layoutFor, Func<string, int> keyCountOf,
        Func<bool> isPro, Func<PadLayout, int?> appLayerOf)
    {
        _settings = settings;
        _layoutFor = layoutFor;
        _keyCountOf = keyCountOf;
        _isPro = isPro;
        _appLayerOf = appLayerOf;
        _link = new PhoneLink(settings.PcId, Environment.MachineName);
        _discovery.PhonesChanged += phones => OnUi(() => OnPhonesChanged(phones));
        _link.Disconnected += phone => OnUi(() => OnDisconnected(phone));
        _link.MessageReceived += message => OnUi(() => OnMessage(message));
        Loc.Instance.LanguageChanged += RaiseTexts;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Raised when the connected phone changes (for the tray tooltip).</summary>
    public event Action? ConnectionChanged;

    /// <summary>A key was pressed on the phone: (layer index, key index). Raised on the UI thread.</summary>
    public event Action<int, int>? KeyPressed;

    /// <summary>The phone turned: true when held sideways. Raised on the UI thread.</summary>
    public event Action<bool>? OrientationChanged;

    public ObservableCollection<PhoneItem> Phones { get; } = [];

    public PhoneInfo? ConnectedPhone => _link.Phone;

    public bool IsConnected => ConnectedPhone is not null;

    public bool IsConnecting => _connecting is not null;

    public bool HasNoPhones => _searched && Phones.Count == 0;

    public bool IsSearching => !_searched;

    public string StatusTitle => ConnectedPhone is { } phone
        ? string.Format(Loc.Instance["ConnectedTo"], phone.Name)
        : Loc.Instance["NotConnected"];

    public string StatusDetail => _connecting is { } phone
        ? string.Format(Loc.Instance["WaitingForApproval"], phone.Name)
        : ConnectedPhone?.Host ?? Loc.Instance["PickAPhone"];

    public string? ErrorText => _lastError is { } e
        ? string.Format(Loc.Instance[$"Error{e.Failure}"], e.PhoneName)
        : null;

    /// <summary>Bound two-way to the error bar: closing the bar clears the error.</summary>
    public bool HasError
    {
        get => _lastError is not null;
        set
        {
            if (!value && _lastError is not null) DismissError();
        }
    }

    public void Start() => _discovery.Start();

    public async Task ConnectAsync(PhoneInfo phone)
    {
        if (IsConnecting) return;
        if (IsConnected) await _link.DisconnectAsync();

        _connecting = phone;
        _lastError = null;
        RefreshAll();

        var result = await _link.ConnectAsync(phone);
        _connecting = null;
        if (result.Connected)
        {
            _settings.LastPhoneId = phone.Id;
            _settings.Save();
            _holdOffPhoneId = null;
            ConnectionChanged?.Invoke();
            // The phone shows no keys until it has a layout, so send it straight away.
            var layout = _layoutFor(phone.Id);
            await SendLayoutAsync(layout);
            await SendThemeAsync(layout);
        }
        else
        {
            _lastError = (result.Failure!.Value, phone.Name);
            // Don't keep retrying a phone that said no or is busy.
            _holdOffPhoneId = phone.Id;
        }
        RefreshAll();
    }

    /// <summary>
    /// Sends the key layout to the connected phone, then which app layer to show; does nothing
    /// when no phone is connected.
    /// </summary>
    public async Task SendLayoutAsync(PadLayout layout)
    {
        await _link.SendAsync(LayoutStore.ToMessage(layout, _isPro()));
        // The layer indexes may have changed with the layout, so this is always sent again.
        _sentAppLayer = _appLayerOf(layout);
        await _link.SendAsync(LayoutStore.AppLayerMessage(_sentAppLayer));
    }

    /// <summary>The app layer the phone was last told to show (null: its normal layers).</summary>
    private int? _sentAppLayer;

    /// <summary>Tells the phone to show the app layer for the app now in front (or its normal layers), if that changed.</summary>
    public Task SendAppLayerAsync(PadLayout layout)
    {
        var layer = _appLayerOf(layout);
        if (layer == _sentAppLayer) return Task.CompletedTask;
        _sentAppLayer = layer;
        return _link.SendAsync(LayoutStore.AppLayerMessage(layer));
    }

    /// <summary>Sends the phone's theme, resolved against this PC's current light/dark mode.</summary>
    public Task SendThemeAsync(PadLayout layout) => _link.SendAsync(LayoutStore.ThemeMessage(layout.Theme, BrandTheme.IsDark));

    public async Task DisconnectAsync()
    {
        // A deliberate disconnect from the PC: stop reconnecting automatically.
        _settings.LastPhoneId = null;
        _settings.Save();
        await _link.DisconnectAsync();
    }

    /// <summary>Re-reads each phone's key count, e.g. after a layout was saved.</summary>
    public void RefreshKeyCounts() => RefreshPhones(_discovery.Phones);

    public void DismissError()
    {
        _lastError = null;
        RefreshAll();
    }

    private void OnPhonesChanged(IReadOnlyList<PhoneInfo> phones)
    {
        _searched = true;
        if (_holdOffPhoneId is { } held && phones.All(p => p.Id != held)) _holdOffPhoneId = null;
        RefreshPhones(phones);

        var last = _settings.LastPhoneId;
        if (!IsConnected && !IsConnecting && last is not null && last != _holdOffPhoneId
            && phones.FirstOrDefault(p => p.Id == last) is { } phone)
        {
            _ = ConnectAsync(phone);
        }
    }

    private void OnMessage(System.Text.Json.Nodes.JsonObject message)
    {
        // The phone only says which key; what it does is looked up on this PC (docs/protocol.md).
        try
        {
            switch (message["type"]?.GetValue<string>())
            {
                case "tap" when message["layer"]?.GetValue<int>() is { } layer && message["button"]?.GetValue<int>() is { } button:
                    KeyPressed?.Invoke(layer, button);
                    break;
                case "orientation" when message["value"]?.GetValue<string>() is "portrait" or "landscape":
                    OrientationChanged?.Invoke(message["value"]!.GetValue<string>() == "landscape");
                    break;
            }
        }
        catch (Exception e) when (e is InvalidOperationException or FormatException)
        {
            // A field of the wrong type: not a message this PC understands; ignore it.
        }
    }

    private void OnDisconnected(PhoneInfo phone)
    {
        _holdOffPhoneId = phone.Id;
        ConnectionChanged?.Invoke();
        RefreshAll();
    }

    private void RefreshPhones(IReadOnlyList<PhoneInfo> phones)
    {
        Phones.Clear();
        foreach (var phone in phones)
        {
            var connected = ConnectedPhone?.Id == phone.Id;
            Phones.Add(new PhoneItem(phone, connected, !connected && !IsConnecting, _keyCountOf(phone.Id)));
        }
        Raise(nameof(HasNoPhones));
        Raise(nameof(IsSearching));
    }

    private void RefreshAll()
    {
        RefreshPhones(_discovery.Phones);
        Raise(nameof(ConnectedPhone));
        Raise(nameof(IsConnected));
        Raise(nameof(IsConnecting));
        Raise(nameof(HasError));
        RaiseTexts();
    }

    private void RaiseTexts()
    {
        Raise(nameof(StatusTitle));
        Raise(nameof(StatusDetail));
        Raise(nameof(ErrorText));
    }

    private void Raise([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    private static void OnUi(Action action) => Application.Current?.Dispatcher.BeginInvoke(action);

    public async ValueTask DisposeAsync()
    {
        Loc.Instance.LanguageChanged -= RaiseTexts;
        _discovery.Dispose();
        await _link.DisposeAsync();
    }
}
