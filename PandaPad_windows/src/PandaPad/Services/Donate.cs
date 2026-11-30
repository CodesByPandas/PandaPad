using System.ComponentModel;
using System.Diagnostics;

namespace PandaPad.Services;

/// <summary>"Buy me a beer": PandaPad is free, donations on Ko-fi are welcome (Settings and About).</summary>
public static class Donate
{
    /// <summary>The donation page.</summary>
    public const string Url = "https://ko-fi.com/codesbypandas";

    /// <summary>Opens the donation page in the browser.</summary>
    public static void OpenPage()
    {
        try
        {
            using (Process.Start(new ProcessStartInfo(Url) { UseShellExecute = true })) { }
        }
        catch (Win32Exception)
        {
            // No browser set up: nothing more we can do.
        }
    }
}
