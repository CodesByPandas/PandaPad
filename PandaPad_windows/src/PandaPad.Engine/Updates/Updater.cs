using System.Net.Http.Headers;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;

namespace PandaPad.Engine.Updates;

/// <summary>A newer release on GitHub, with the .exe to download.</summary>
/// <param name="Version">The release's version, from its tag ("v1.0.2" → 1.0.2).</param>
/// <param name="Download">The release's <c>PandaPad.exe</c>.</param>
/// <param name="Size">The file's size in bytes, as GitHub lists it.</param>
/// <param name="Sha256">The file's SHA-256 as GitHub lists it (lowercase hex), or null when GitHub gives none.</param>
/// <param name="Page">The release's page, for "download it yourself" when installing isn't possible.</param>
public sealed record UpdateInfo(Version Version, Uri Download, long Size, string? Sha256, Uri Page);

/// <summary>
/// Updates PandaPad from its GitHub releases: finds a newer release, downloads its
/// <c>PandaPad.exe</c> (checked against the size and SHA-256 GitHub lists), and
/// puts it in place of the running program. Windows doesn't let a running program's file be
/// overwritten, but it can be renamed: the running file becomes "&lt;name&gt;.old" (deleted on the next
/// start, see <see cref="CleanUp"/>) and the new file takes its name.
/// </summary>
public sealed class Updater(HttpClient http, string repository = Updater.Repository, Uri? apiBase = null)
{
    /// <summary>Where the releases are.</summary>
    public const string Repository = "CodesByPandas/pandapad";

    /// <summary>Downloads may only come from GitHub's own servers (or the test server <c>apiBase</c> points to).</summary>
    private static readonly string[] DownloadHosts = ["github.com", "objects.githubusercontent.com", "release-assets.githubusercontent.com"];

    private readonly Uri _api = apiBase ?? new Uri("https://api.github.com/");

    /// <summary>
    /// The program's file name in a release, for Intel/AMD PCs (x64). The version is in the
    /// release's tag, not the name.
    /// </summary>
    public const string ProgramFile = "PandaPad.exe";

    /// <summary>The program for Windows on ARM (native ARM64), in the same release.</summary>
    public const string Arm64ProgramFile = "PandaPad-arm64.exe";

    /// <summary>
    /// The latest release, if it's newer than <paramref name="current"/> and has a program for
    /// this PC (see <see cref="FileNames"/>); otherwise null. Throws <see cref="HttpRequestException"/>
    /// when GitHub can't be reached. <paramref name="processor"/> is the PC's processor
    /// (<see cref="RuntimeInformation.OSArchitecture"/> unless a test says otherwise).
    /// </summary>
    public async Task<UpdateInfo?> CheckAsync(Version current, CancellationToken cancel = default, Architecture? processor = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(_api, $"repos/{repository}/releases/latest"));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        request.Headers.UserAgent.Add(new ProductInfoHeaderValue("PandaPad-Updater", current.ToString(3)));
        using var response = await http.SendAsync(request, cancel);
        // No release yet (404) is not an error: there's simply nothing newer.
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();

        using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancel), cancellationToken: cancel);
        var release = json.RootElement;
        if (release.TryGetProperty("draft", out var draft) && draft.GetBoolean()) return null;
        if (release.TryGetProperty("prerelease", out var pre) && pre.GetBoolean()) return null;
        if (ParseVersion(Text(release, "tag_name")) is not { } version || version <= Normal(current)) return null;
        if (!Uri.TryCreate(Text(release, "html_url"), UriKind.Absolute, out var page)) return null;
        if (!release.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array) return null;

        var names = FileNames(processor ?? RuntimeInformation.OSArchitecture, version);
        var program = assets.EnumerateArray()
            .Where(a => names.Contains(Text(a, "name"), StringComparer.OrdinalIgnoreCase))
            .OrderBy(a => Array.FindIndex(names, n => n.Equals(Text(a, "name"), StringComparison.OrdinalIgnoreCase)))
            .Take(1);
        foreach (var asset in program)
        {
            if (!Uri.TryCreate(Text(asset, "browser_download_url"), UriKind.Absolute, out var download) || !IsAllowedHost(download)) return null;
            var size = asset.TryGetProperty("size", out var s) && s.TryGetInt64(out var bytes) ? bytes : 0;
            // GitHub lists "sha256:<hex>" for release files.
            var digest = Text(asset, "digest");
            var sha256 = digest?.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) == true ? digest[7..].ToLowerInvariant() : null;
            return size > 0 ? new UpdateInfo(version, download, size, sha256, page) : null;
        }
        return null;
    }

    /// <summary>
    /// Downloads the update into <paramref name="folder"/> and checks it. Returns the file's
    /// path; throws <see cref="InvalidDataException"/> when the file isn't what GitHub listed
    /// (the partial file is deleted).
    /// </summary>
    public async Task<string> DownloadAsync(UpdateInfo update, string folder, IProgress<double>? progress = null, CancellationToken cancel = default)
    {
        Directory.CreateDirectory(folder);
        var target = Path.Combine(folder, $"PandaPad-{update.Version.ToString(3)}.exe");
        var partial = target + ".download";
        try
        {
            using (var response = await http.GetAsync(update.Download, HttpCompletionOption.ResponseHeadersRead, cancel))
            {
                response.EnsureSuccessStatusCode();
                // Redirects (to GitHub's file servers) must stay on GitHub too.
                if (response.RequestMessage?.RequestUri is { } final && !IsAllowedHost(final)) throw new InvalidDataException("Unexpected download server.");
                await using var input = await response.Content.ReadAsStreamAsync(cancel);
                await using var output = File.Create(partial);
                using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                var buffer = new byte[81920];
                long total = 0;
                int read;
                while ((read = await input.ReadAsync(buffer, cancel)) > 0)
                {
                    total += read;
                    if (total > update.Size) throw new InvalidDataException("The download is bigger than the release says.");
                    hash.AppendData(buffer, 0, read);
                    await output.WriteAsync(buffer.AsMemory(0, read), cancel);
                    progress?.Report((double)total / update.Size);
                }
                if (total != update.Size) throw new InvalidDataException("The download is incomplete.");
                if (update.Sha256 is { } expected && Convert.ToHexStringLower(hash.GetHashAndReset()) != expected)
                    throw new InvalidDataException("The download doesn't match the release's checksum.");
            }
            File.Move(partial, target, overwrite: true);
            return target;
        }
        catch
        {
            TryDelete(partial);
            throw;
        }
    }

    /// <summary>
    /// Puts <paramref name="downloaded"/> in place of <paramref name="program"/> (the running
    /// .exe), keeping the old one as "&lt;program&gt;.old" until <see cref="CleanUp"/>. If anything
    /// fails, the old program is put back and the exception is thrown (e.g.
    /// <see cref="UnauthorizedAccessException"/> when the folder isn't writable).
    /// </summary>
    public static void Install(string downloaded, string program)
    {
        var old = program + ".old";
        TryDelete(old);
        File.Move(program, old);
        try
        {
            File.Move(downloaded, program);
        }
        catch
        {
            File.Move(old, program);
            throw;
        }
    }

    /// <summary>
    /// The release files that fit a PC with <paramref name="processor"/>, best first. Windows on ARM
    /// gets the native ARM64 build, or else the x64 one (Windows 11 on ARM runs it emulated). It
    /// goes by the PC, not the running copy, so an x64 copy on an ARM PC moves to the native
    /// build with its next update. Releases up to 1.0.3 named the x64 file "PandaPad-&lt;version&gt;.exe",
    /// which still counts.
    /// </summary>
    public static string[] FileNames(Architecture processor, Version version)
    {
        string[] x64 = [ProgramFile, $"PandaPad-{version.ToString(3)}.exe"];
        return processor == Architecture.Arm64 ? [Arm64ProgramFile, .. x64] : x64;
    }

    /// <summary>Deletes the program left behind by the last update, once it's no longer running.</summary>
    public static void CleanUp(string program) => TryDelete(program + ".old");

    /// <summary>"v1.0.2" or "1.0.2" → 1.0.2; null for anything else.</summary>
    public static Version? ParseVersion(string? tag)
    {
        var text = tag?.Trim().TrimStart('v', 'V') ?? "";
        return Version.TryParse(text, out var version) && version.Build >= 0 && version.Revision < 0 ? version : null;
    }

    /// <summary>1.0.1.0 (an assembly version) → 1.0.1, so it compares with release tags.</summary>
    private static Version Normal(Version v) => new(v.Major, v.Minor, Math.Max(v.Build, 0));

    private bool IsAllowedHost(Uri uri) =>
        (uri.Scheme == Uri.UriSchemeHttps && DownloadHosts.Contains(uri.Host, StringComparer.OrdinalIgnoreCase))
        || (uri.Host == _api.Host && uri.Scheme == _api.Scheme && uri.Port == _api.Port);

    private static string? Text(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static void TryDelete(string path)
    {
        try { File.Delete(path); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
