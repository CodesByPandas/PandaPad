using System.Windows;
using System.Windows.Input;
using PandaPad.Engine.Layout;
using Wpf.Ui.Controls;

namespace PandaPad.Views;

/// <summary>Asks for the web address a key opens. Accepts "youtube.com" as well as full http/https addresses.</summary>
public partial class WebsiteWindow : FluentWindow
{
    public WebsiteWindow(string? current = null)
    {
        InitializeComponent();
        Address.Text = current ?? "";
        Loaded += (_, _) =>
        {
            Address.Focus();
            Address.SelectAll();
        };
    }

    /// <summary>The address to open, after the window returns true.</summary>
    public Uri? Result { get; private set; }

    private void OnAddressChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        var valid = WebAddress.Parse(Address.Text) is not null;
        OkButton.IsEnabled = valid;
        // Only point out a problem once there's something to judge.
        Problem.Visibility = valid || string.IsNullOrWhiteSpace(Address.Text) ? Visibility.Collapsed : Visibility.Visible;
    }

    private void OnAddressKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && OkButton.IsEnabled) OnOk(sender, e);
    }

    private void OnOk(object sender, RoutedEventArgs e)
    {
        Result = WebAddress.Parse(Address.Text);
        if (Result is not null) DialogResult = true;
    }

    private void OnCancel(object sender, RoutedEventArgs e) => DialogResult = false;
}
