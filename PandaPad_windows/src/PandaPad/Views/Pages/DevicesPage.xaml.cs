using System.Windows;
using System.Windows.Controls;
using PandaPad.Services;

namespace PandaPad.Views.Pages;

/// <summary>Shows the connected phone and the phones running PandaPad on this network.</summary>
public partial class DevicesPage : Page
{
    public DevicesPage()
    {
        InitializeComponent();
        DataContext = App.Connection;
    }

    private async void OnConnect(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is PhoneItem item)
            await App.Connection.ConnectAsync(item.Phone);
    }

    private async void OnDisconnect(object sender, RoutedEventArgs e) => await App.Connection.DisconnectAsync();
}
