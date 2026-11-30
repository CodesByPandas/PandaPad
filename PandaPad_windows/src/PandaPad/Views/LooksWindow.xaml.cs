using System.Windows;
using PandaPad.Services;
using Wpf.Ui.Controls;

namespace PandaPad.Views;

/// <summary>
/// A key's label, icon and color. Keys that open or switch to an app keep the app's icon, so
/// for them only the label and color are offered. Edits apply to the key straight away (the
/// grid behind shows them), so there's nothing to confirm: Done just closes.
/// </summary>
public partial class LooksWindow : FluentWindow
{
    public LooksWindow(KeySlot slot)
    {
        InitializeComponent();
        DataContext = slot;
        Loaded += async (_, _) => await slot.RestoreAppIconAsync();
    }

    private void OnDone(object sender, RoutedEventArgs e) => Close();
}
