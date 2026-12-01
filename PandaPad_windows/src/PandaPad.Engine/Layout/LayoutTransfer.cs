using System.Text.Json;
using System.Text.Json.Nodes;

namespace PandaPad.Engine.Layout;

/// <summary>
/// Exports and imports a phone's whole setup (layers, keys, their apps and icons, and the
/// theme) as a ".pandapad" file, e.g. to copy one phone's keys to another.
/// </summary>
public static class LayoutTransfer
{
    public const string FileExtension = ".pandapad";

    private const string Format = "pandapad-layout";
    private const int Version = 1;

    /// <summary>Files bigger than this aren't layouts (40 keys × 13 layers with icons is well under 10 MB).</summary>
    private const long MaxFileBytes = 10 * 1024 * 1024;

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static string Export(PadLayout layout)
    {
        var file = new JsonObject
        {
            ["format"] = Format,
            ["version"] = Version,
            ["exported"] = DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm"),
            ["layout"] = JsonSerializer.SerializeToNode(layout),
        };
        return file.ToJsonString(JsonOptions);
    }

    /// <summary>
    /// Reads an exported file. Also accepts a phone's own layout file from the layouts folder.
    /// Returns null if it isn't a PandaPad layout. The result is repaired like a saved layout
    /// (a grid within the limits, 1–3 layers, up to 10 app layers) and keeps only actions this version knows how to run.
    /// </summary>
    public static PadLayout? Import(string path)
    {
        try
        {
            if (new FileInfo(path).Length > MaxFileBytes) return null;
            var root = JsonNode.Parse(File.ReadAllText(path)) as JsonObject;
            if (root is null) return null;

            JsonNode? layoutNode = root;
            if (root["format"] is not null)
            {
                if (root["format"]?.GetValue<string>() != Format || root["version"]?.GetValue<int>() is not (> 0 and <= Version)) return null;
                layoutNode = root["layout"];
            }
            if (layoutNode?["layers"] is not JsonArray) return null;

            var layout = layoutNode.Deserialize<PadLayout>();
            if (layout is null) return null;

            foreach (var button in (layout.Layers ?? []).Concat(layout.AppLayers ?? []).SelectMany(l => l?.Buttons ?? []).Concat(layout.Pinned ?? []).OfType<PadButton>())
            {
                button.Label ??= "";
                button.Icon ??= "";
                if (button.Color is not null && !PadTheme.IsHexColor(button.Color)) button.Color = null;
                if (button.Action is { } action && !IsUsable(action)) button.Action = null;
            }
            return layout.Normalize();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }

    /// <summary>Only actions this version can run, with a target that makes sense for them.</summary>
    private static bool IsUsable(PadAction action) => action.Type switch
    {
        PadAction.OpenApp => !string.IsNullOrWhiteSpace(action.Target),
        PadAction.OpenUrl => WebAddress.Parse(action.Target) is not null,
        PadAction.RunMacro => action.Command?.Normalize().IsUsable == true,
        _ => false,
    };

    /// <summary>The apps and files the layout's keys open, by name, for the "replace?" question.</summary>
    public static IReadOnlyList<string> AppsOpened(PadLayout layout) =>
        layout.AllButtons().Select(b => b.Action).OfType<PadAction>()
            .Select(a => a.Type switch
            {
                PadAction.OpenApp => string.IsNullOrWhiteSpace(a.Name) ? NameOf(a.Target) : a.Name,
                // A macro that opens a file: the file could be a program, so it's named too.
                PadAction.RunMacro when a.Command?.Type == Macros.MacroCommand.OpenPath => NameOf(a.Command.Target),
                _ => null,
            })
            .OfType<string>()
            .Where(name => name.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    /// <summary>"report.xlsx" for a file, "Projects" for a folder, and the path itself for a drive ("C:\"), which has no name.</summary>
    private static string NameOf(string path)
    {
        var name = Path.GetFileName(path.TrimEnd('\\', '/'));
        return name.Length > 0 ? name : path.Trim();
    }

    public static int KeyCount(PadLayout layout) => layout.AllButtons().Count();
}
