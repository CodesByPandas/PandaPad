using Zeroconf;

namespace PandaPad.Engine.Connection;

/// <summary>
/// Looks for phones running PandaPad on the local network, every few seconds.
/// Phones announce the mDNS service <c>_pandapad._tcp</c> only while the app is open,
/// so <see cref="Phones"/> lists exactly the phones that can be connected to.
/// </summary>
public sealed class PhoneDiscovery : IDisposable
{
    public const string ServiceType = "_pandapad._tcp.local.";

    private static readonly TimeSpan ScanTime = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(2);

    private readonly CancellationTokenSource _stop = new();
    private Task? _loop;

    public IReadOnlyList<PhoneInfo> Phones { get; private set; } = [];

    /// <summary>Raised on a background thread whenever <see cref="Phones"/> changes.</summary>
    public event Action<IReadOnlyList<PhoneInfo>>? PhonesChanged;

    public void Start() => _loop ??= Task.Run(() => LoopAsync(_stop.Token));

    private async Task LoopAsync(CancellationToken stop)
    {
        while (!stop.IsCancellationRequested)
        {
            try
            {
                var hosts = await ZeroconfResolver.ResolveAsync(ServiceType, ScanTime, cancellationToken: stop);
                Update(Merge(hosts.SelectMany(ToPhones)));
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested)
            {
                return;
            }
            catch (Exception)
            {
                // Network changes (Wi-Fi off, adapter switching) make a scan fail; try again next round.
            }

            try { await Task.Delay(Pause, stop); }
            catch (OperationCanceledException) { return; }
        }
    }

    /// <summary>
    /// One entry per phone. A phone can be announced more than once ("Pixel", "Pixel (2)"), when
    /// its OS kept an old announcement after the app restarted; the old one's port is usually dead.
    /// The newest-looking announcement goes first, the others become fallbacks.
    /// </summary>
    internal static List<PhoneInfo> Merge(IEnumerable<(PhoneInfo Phone, int Copy)> found) =>
        found
            .GroupBy(f => f.Phone.Id)
            .Select(g =>
            {
                var ordered = g.OrderByDescending(f => f.Copy).Select(f => f.Phone).ToList();
                return ordered[0] with { FallbackPorts = ordered.Skip(1).Select(p => p.Port).Distinct().Where(p => p != ordered[0].Port).ToList() };
            })
            .OrderBy(p => p.Name)
            .ToList();

    /// <summary>The "(2)" in "Pixel (2)._pandapad._tcp.local.": which copy of the announcement this is (1 if none).</summary>
    internal static int CopyNumber(string serviceName)
    {
        var instance = serviceName.Split("._pandapad", 2)[0];
        var open = instance.LastIndexOf(" (", StringComparison.Ordinal);
        return open >= 0 && instance.EndsWith(')') && int.TryParse(instance[(open + 2)..^1], out var n) ? n : 1;
    }

    internal static IEnumerable<(PhoneInfo Phone, int Copy)> ToPhones(IZeroconfHost host)
    {
        foreach (var (serviceName, service) in host.Services)
        {
            var txt = service.Properties.SelectMany(p => p).GroupBy(p => p.Key).ToDictionary(g => g.Key, g => g.First().Value);
            if (!txt.TryGetValue("id", out var id) || string.IsNullOrEmpty(id)) continue;

            var name = txt.TryGetValue("name", out var n) && !string.IsNullOrWhiteSpace(n) ? n : host.DisplayName;
            var version = txt.TryGetValue("v", out var v) && int.TryParse(v, out var parsed) ? parsed : 0;
            // Prefer an IPv4 address: phones' IPv6 link-local addresses need a scope id to be reachable.
            var address = host.IPAddresses.FirstOrDefault(a => a.Contains('.')) ?? host.IPAddress;
            yield return (new PhoneInfo(id, name, address, service.Port, version), CopyNumber(serviceName));
        }
    }

    private void Update(IReadOnlyList<PhoneInfo> phones)
    {
        if (phones.SequenceEqual(Phones)) return;
        Phones = phones;
        PhonesChanged?.Invoke(phones);
    }

    public void Dispose()
    {
        _stop.Cancel();
        _stop.Dispose();
    }
}
