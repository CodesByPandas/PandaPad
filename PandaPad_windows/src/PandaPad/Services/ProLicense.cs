using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using PandaPad.Engine.Licensing;

namespace PandaPad.Services;

/// <summary>
/// Whether Pro is unlocked. PandaPad is open source: anyone who builds it from source gets Pro.
/// The official release (built with -p:OfficialBuild=true, see the publish profile) unlocks Pro
/// with a supporter key, the thank-you for buying the maker a beer.
/// </summary>
public sealed class ProLicense : INotifyPropertyChanged
{
    /// <summary>The maintainer's public key; keys are made with tools/PandaPad.KeyGen.</summary>
    private const string PublicKey =
        "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAECGnrbHoAU/jXkGcejwIgmc2SlroYsG/oFBT79PfeUqkByPYxojC1X9RpoCztKJ/q+D/1MDlLoKM025M/F1pNzQ==";

    /// <summary>Where "Buy me a beer" goes (Settings and About). Null would hide the buttons.</summary>
    public static string? DonateUrl { get; } = "https://ko-fi.com/codesbypandas";

    private readonly AppSettings _settings;
    private SupporterInfo? _supporter;

    public ProLicense(AppSettings settings)
    {
        _settings = settings;
        _supporter = SupporterKey.Verify(settings.SupporterKey, PublicKey);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Built from source rather than downloaded as the official release: Pro is simply on.</summary>
    public static bool IsSourceBuild =>
#if OFFICIAL_BUILD
        false;
#else
        true;
#endif

    /// <summary><see cref="IsSourceBuild"/> for bindings (they can't read static properties through the data context).</summary>
    public bool BuiltFromSource => IsSourceBuild;

    public bool IsUnlocked => IsSourceBuild || _supporter is not null;

    public bool HasKey => _supporter is not null;

    /// <summary>The key box is offered in the official build until a key is in.</summary>
    public bool NeedsKey => !IsUnlocked;

    public string? SupporterName => _supporter?.Name;

    public bool CanDonate => DonateUrl is not null;

    /// <summary>Opens the "buy me a beer" page in the browser.</summary>
    public static void OpenDonatePage()
    {
        if (DonateUrl is not { } url) return;
        try
        {
            using (Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })) { }
        }
        catch (Win32Exception)
        {
            // No browser set up: nothing more we can do.
        }
    }

    /// <summary>Checks and saves a key. False if it isn't a valid supporter key.</summary>
    public bool Activate(string key)
    {
        if (SupporterKey.Verify(key, PublicKey) is not { } supporter) return false;
        _supporter = supporter;
        _settings.SupporterKey = key.Trim();
        _settings.Save();
        RaiseAll();
        return true;
    }

    public void RemoveKey()
    {
        _supporter = null;
        _settings.SupporterKey = null;
        _settings.Save();
        RaiseAll();
    }

    private void RaiseAll([CallerMemberName] string? _ = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
}
