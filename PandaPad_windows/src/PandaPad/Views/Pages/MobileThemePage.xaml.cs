using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PandaPad.Services;
using WinForms = System.Windows.Forms;

namespace PandaPad.Views.Pages;

/// <summary>How the connected phone looks: like this PC (light/dark) or a custom background color.</summary>
public partial class MobileThemePage : Page
{
    /// <summary>Quick picks: dark ones first, then light ones. The brand colors lead each group.</summary>
    private static readonly KeyColor[] BackgroundSwatches =
    [
        new("#1E1E1E"), new("#000000"), new("#1A2238"), new("#1F3A2B"), new("#3A1F2E"), new("#2F2F2F"),
        new("#DDDDDD"), new("#FFFFFF"), new("#F4EAD5"), new("#DCEFD2"), new("#D6E6F5"), new("#F6D9E4"),
    ];

    public MobileThemePage()
    {
        InitializeComponent();
        DataContext = App.Layout;
        Swatches.ItemsSource = BackgroundSwatches;
    }

    private void OnSwatchPicked(object sender, SelectionChangedEventArgs e)
    {
        if (Swatches.SelectedItem is not KeyColor color) return;
        App.Layout.BackgroundHex = color.Hex;
        // A swatch is a one-shot pick, not a lasting selection: the color box shows the current value.
        Swatches.SelectedItem = null;
    }

    /// <summary>The full Windows color picker, for any color.</summary>
    private void OnPickColor(object sender, RoutedEventArgs e)
    {
        var current = System.Drawing.ColorTranslator.FromHtml(App.Layout.BackgroundHex);
        using var dialog = new WinForms.ColorDialog { Color = current, FullOpen = true, AnyColor = true };
        if (dialog.ShowDialog() != WinForms.DialogResult.OK) return;
        App.Layout.BackgroundHex = $"#{dialog.Color.R:X2}{dialog.Color.G:X2}{dialog.Color.B:X2}";
    }

    /// <summary>Enter applies a typed hex color without having to leave the box.</summary>
    private void OnHexKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && sender is TextBox box)
            box.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
    }

    private void OnGoToDevices(object sender, RoutedEventArgs e) =>
        (Window.GetWindow(this) as MainWindow)?.ShowPage(typeof(DevicesPage));
}
