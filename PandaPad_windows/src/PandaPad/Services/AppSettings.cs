using System.IO;
using System.Text.Json;

namespace PandaPad.Services;

/// <summary>User preferences, saved as JSON in %AppData%\PandaPad\settings.json.</summary>
public sealed class AppSettings
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PandaPad", "settings.json");

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    /// <summary>Language code ("en", "el", ...), or null to follow Windows.</summary>
    public string? Language { get; set; }

    /// <summary>This PC's PandaPad id, sent to phones in "hello" (they remember PCs they allowed).</summary>
    public string PcId { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>
    /// Set once "start with the computer" got its default (on). From then on only the user's
    /// choice in Settings counts.
    /// </summary>
    public bool StartupConfigured { get; set; }

    /// <summary>The phone to reconnect to automatically when it shows up; null after "Disconnect".</summary>
    public string? LastPhoneId { get; set; }

    /// <summary>The supporter key that unlocks Pro in the official build (see <see cref="ProLicense"/>).</summary>
    public string? SupporterKey { get; set; }

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new AppSettings();
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            // A broken or locked file must not stop the app; start from defaults.
        }
        return new AppSettings();
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this, JsonOptions));
    }
}
