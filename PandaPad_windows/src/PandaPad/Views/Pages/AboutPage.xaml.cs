using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using PandaPad.Services;

namespace PandaPad.Views.Pages;

/// <summary>About PandaPad and CodesByPandas, with a link to our GitHub.</summary>
public partial class AboutPage : Page
{
    private const string GitHubUrl = "https://github.com/CodesByPandas";

    public AboutPage()
    {
        InitializeComponent();
        ShowVersion();
        Loc.Instance.LanguageChanged += ShowVersion;
        Unloaded += (_, _) => Loc.Instance.LanguageChanged -= ShowVersion;
    }

    /// <summary>"Version 0.1.0", from the app's &lt;Version&gt; in PandaPad.csproj.</summary>
    private void ShowVersion()
    {
        var version = typeof(App).Assembly.GetName().Version;
        VersionText.Text = string.Format(Loc.Instance["AboutVersion"], version is null ? "" : version.ToString(3));
    }

    private void OnBuyBeer(object sender, RoutedEventArgs e) => Donate.OpenPage();

    private void OnPayPal(object sender, RoutedEventArgs e) => Donate.OpenPayPal();

    private void OnGitHub(object sender, RoutedEventArgs e)
    {
        try
        {
            using (Process.Start(new ProcessStartInfo(GitHubUrl) { UseShellExecute = true })) { }
        }
        catch (Win32Exception)
        {
            // No browser set up: nothing more we can do.
        }
    }
}
