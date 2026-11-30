using System.ComponentModel;
using PandaPad.Services;
using PandaPad.Views.Pages;
using Wpf.Ui.Controls;

namespace PandaPad;

public partial class MainWindow : FluentWindow
{
    public MainWindow()
    {
        InitializeComponent();
        BrandTheme.Watch(this);
        Navigation.Loaded += (_, _) => Navigation.Navigate(typeof(ButtonsPage));
    }

    /// <summary>Opens a section of the side menu from inside a page.</summary>
    public void ShowPage(Type page) => Navigation.Navigate(page);

    /// <summary>The close button hides the window; PandaPad keeps running in the tray.</summary>
    protected override void OnClosing(CancelEventArgs e)
    {
        if (!App.IsQuitting)
        {
            e.Cancel = true;
            Hide();
        }
        base.OnClosing(e);
    }
}
