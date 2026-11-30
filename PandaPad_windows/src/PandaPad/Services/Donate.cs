using System.ComponentModel;
using System.Diagnostics;

namespace PandaPad.Services;

/// <summary>
/// Donations: PandaPad is free, a beer is welcome. Two ways, both in Settings and About:
/// Ko-fi ("Buy me a beer") and PayPal.
/// </summary>
public static class Donate
{
    /// <summary>The Ko-fi page ("Buy me a beer").</summary>
    public const string Url = "https://ko-fi.com/codesbypandas";

    /// <summary>The PayPal.Me page.</summary>
    public const string PayPalUrl = "https://paypal.me/CodesBypandas";

    /// <summary>Opens the Ko-fi page in the browser.</summary>
    public static void OpenPage() => Open(Url);

    /// <summary>Opens the PayPal page in the browser.</summary>
    public static void OpenPayPal() => Open(PayPalUrl);

    private static void Open(string url)
    {
        try
        {
            using (Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })) { }
        }
        catch (Win32Exception)
        {
            // No browser set up: nothing more we can do.
        }
    }
}
