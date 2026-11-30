using System.ComponentModel;
using System.Globalization;
using System.Resources;

namespace PandaPad.Services;

/// <summary>
/// Translated strings, switchable while the app runs.
/// XAML binds with <c>{Binding [Key], Source={x:Static services:Loc.Instance}}</c>;
/// changing <see cref="LanguageCode"/> refreshes every binding at once.
/// </summary>
public sealed class Loc : INotifyPropertyChanged
{
    public static Loc Instance { get; } = new();

    /// <summary>The app's languages, each shown in its own name.</summary>
    public static IReadOnlyList<(string Code, string Name)> Languages { get; } =
    [
        ("en", "English"),
        ("el", "Ελληνικά"),
        ("it", "Italiano"),
        ("es", "Español"),
        ("de", "Deutsch"),
    ];

    private static readonly ResourceManager Resources =
        new("PandaPad.Resources.Strings", typeof(Loc).Assembly);

    private CultureInfo _culture = CultureInfo.CurrentUICulture;
    private string? _languageCode;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Raised after the language changed, for UI outside WPF (the tray menu).</summary>
    public event Action? LanguageChanged;

    public string this[string key] => Resources.GetString(key, _culture) ?? key;

    /// <summary>A language code from <see cref="Languages"/>, or null to follow Windows.</summary>
    public string? LanguageCode
    {
        get => _languageCode;
        set
        {
            _languageCode = Languages.Any(l => l.Code == value) ? value : null;
            _culture = _languageCode is null ? CultureInfo.InstalledUICulture : new CultureInfo(_languageCode);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(LanguageCode)));
            LanguageChanged?.Invoke();
        }
    }
}
