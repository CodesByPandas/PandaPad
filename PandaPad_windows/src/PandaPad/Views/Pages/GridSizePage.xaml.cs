using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using PandaPad.Engine.Layout;
using PandaPad.Services;

namespace PandaPad.Views.Pages;

/// <summary>
/// Pro: how many keys the connected phone shows per layer, as columns and rows (the phone held
/// upright). The preview follows the choice; "Apply" changes the layout, asking first when keys
/// would be removed.
/// </summary>
public partial class GridSizePage : Page
{
    public GridSizePage()
    {
        InitializeComponent();
        ColumnsBox.ItemsSource = Enumerable.Range(PadGrid.MinColumns, PadGrid.MaxColumns - PadGrid.MinColumns + 1).ToList();
        RowsBox.ItemsSource = Enumerable.Range(PadGrid.MinRows, PadGrid.MaxRows - PadGrid.MinRows + 1).ToList();
        ShowCurrent();

        PropertyChangedEventHandler onLayout = (_, e) =>
        {
            // Another phone connected (its own grid), or the layout was replaced by an import.
            if (e.PropertyName == nameof(LayoutEditor.Grid)) ShowCurrent();
            // The phone turned: the preview turns with it.
            else if (e.PropertyName == nameof(LayoutEditor.IsLandscape)) ShowChoice();
        };
        App.Layout.PropertyChanged += onLayout;
        Loc.Instance.LanguageChanged += ShowChoice;
        Unloaded += (_, _) =>
        {
            App.Layout.PropertyChanged -= onLayout;
            Loc.Instance.LanguageChanged -= ShowChoice;
        };
    }

    /// <summary>The size picked in the boxes (not applied yet).</summary>
    private PadGrid Chosen => new()
    {
        Columns = ColumnsBox.SelectedItem as int? ?? App.Layout.Grid.Columns,
        Rows = RowsBox.SelectedItem as int? ?? App.Layout.Grid.Rows,
    };

    /// <summary>Puts the phone's current grid in the boxes.</summary>
    private void ShowCurrent()
    {
        ColumnsBox.SelectedItem = App.Layout.Grid.Columns;
        RowsBox.SelectedItem = App.Layout.Grid.Rows;
        ShowChoice();
    }

    private void OnSizeChanged(object sender, SelectionChangedEventArgs e) => ShowChoice();

    /// <summary>
    /// The preview, the key count and the Apply button follow the boxes. The preview is held the
    /// way the phone is: sideways, the phone lies on its side and columns and rows swap.
    /// </summary>
    private void ShowChoice()
    {
        if (ColumnsBox is null || RowsBox is null || Preview is null) return;
        var grid = Chosen;
        var sideways = App.Layout.IsLandscape;
        Phone.Width = sideways ? 460 : 220;
        Phone.Height = sideways ? 220 : 460;
        Preview.ItemsPanel = PanelFor(sideways ? new PadGrid { Columns = grid.Rows, Rows = grid.Columns } : grid);
        Preview.ItemsSource = Enumerable.Range(0, grid.Columns * grid.Rows).ToList();
        KeyCountText.Text = string.Format(Loc.Instance["GridKeyCount"], grid.Columns * grid.Rows);
        ApplyButton.IsEnabled = grid != App.Layout.Grid;
    }

    /// <summary>The preview's key grid: <paramref name="grid"/>'s columns and rows, keys filling the phone.</summary>
    private static ItemsPanelTemplate PanelFor(PadGrid grid)
    {
        var factory = new FrameworkElementFactory(typeof(UniformGrid));
        factory.SetValue(UniformGrid.ColumnsProperty, grid.Columns);
        factory.SetValue(UniformGrid.RowsProperty, grid.Rows);
        return new ItemsPanelTemplate(factory);
    }

    /// <summary>Applies the size (Pro), after asking when keys outside the new grid would be removed.</summary>
    private async void OnApply(object sender, RoutedEventArgs e)
    {
        var grid = Chosen;
        if (grid == App.Layout.Grid) return;
        if (!await ProGate.AllowAsync(this, "ProFeatureGrid")) return;

        var removed = App.Layout.KeysOutside(grid);
        if (removed > 0)
        {
            var confirm = new Wpf.Ui.Controls.MessageBox
            {
                Title = string.Format(Loc.Instance["GridShrinkTitle"], removed),
                Content = new TextBlock { Text = string.Format(Loc.Instance["GridShrinkBody"], removed), TextWrapping = TextWrapping.Wrap, MaxWidth = 420 },
                PrimaryButtonText = Loc.Instance["GridShrinkConfirm"],
                PrimaryButtonAppearance = Wpf.Ui.Controls.ControlAppearance.Danger,
                CloseButtonText = Loc.Instance["Cancel"],
            };
            if (await confirm.ShowDialogAsync() != Wpf.Ui.Controls.MessageBoxResult.Primary) return;
            // The phone may have disconnected, or another one connected, while the question was open.
            if (App.Connection.ConnectedPhone is null || App.Layout.KeysOutside(grid) != removed) return;
        }
        App.Layout.ResizeGrid(grid);
        ShowChoice();
    }

    private void OnGoToDevices(object sender, RoutedEventArgs e) =>
        (Window.GetWindow(this) as MainWindow)?.ShowPage(typeof(DevicesPage));
}
