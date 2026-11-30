using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using Wpf.Ui.Controls;
using PandaPad.Engine.Layout;
using PandaPad.Services;
using PandaPad.Views;

namespace PandaPad.Views.Pages;

/// <summary>The key layout editor: layers, the phone's key grid, and the selected key's look.</summary>
public partial class ButtonsPage : Page
{
    public ButtonsPage()
    {
        InitializeComponent();
        DataContext = App.Layout;
    }

    private void OnGoToDevices(object sender, RoutedEventArgs e) =>
        (Window.GetWindow(this) as MainWindow)?.ShowPage(typeof(DevicesPage));

    private string FileFilter => $"{Loc.Instance["LayoutFileType"]} (*{LayoutTransfer.FileExtension})|*{LayoutTransfer.FileExtension}";

    /// <summary>Saves the connected phone's setup (keys, apps, icons, theme) to a file.</summary>
    private void OnExport(object sender, RoutedEventArgs e)
    {
        var phone = App.Connection.ConnectedPhone?.Name ?? "PandaPad";
        var dialog = new SaveFileDialog
        {
            Filter = FileFilter,
            DefaultExt = LayoutTransfer.FileExtension,
            FileName = SafeFileName($"PandaPad - {phone} - {DateTime.Now:yyyy-MM-dd}") + LayoutTransfer.FileExtension,
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        };
        if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;

        App.Layout.Flush();
        try
        {
            File.WriteAllText(dialog.FileName, LayoutTransfer.Export(App.Layout.Layout));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _ = ShowMessageAsync(Loc.Instance["ExportFailed"], ex.Message);
        }
    }

    /// <summary>
    /// Replaces the connected phone's setup with one from a file, after a confirmation that names
    /// the apps the file's keys would open on this PC.
    /// </summary>
    private async void OnImport(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = FileFilter,
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        };
        if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;

        if (LayoutTransfer.Import(dialog.FileName) is not { } imported)
        {
            await ShowMessageAsync(Loc.Instance["ImportInvalidTitle"], Loc.Instance["ImportInvalid"]);
            return;
        }

        var phone = App.Connection.ConnectedPhone?.Name ?? "";
        var apps = LayoutTransfer.AppsOpened(imported);
        var text = string.Format(Loc.Instance["ImportBody"], phone, LayoutTransfer.KeyCount(imported));
        if (apps.Count > 0) text += "\n\n" + string.Format(Loc.Instance["ImportApps"], string.Join(", ", apps));

        var confirm = new Wpf.Ui.Controls.MessageBox
        {
            Title = string.Format(Loc.Instance["ImportTitle"], phone),
            Content = new System.Windows.Controls.TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, MaxWidth = 420 },
            PrimaryButtonText = Loc.Instance["ImportReplace"],
            PrimaryButtonAppearance = Wpf.Ui.Controls.ControlAppearance.Danger,
            CloseButtonText = Loc.Instance["Cancel"],
        };
        if (await confirm.ShowDialogAsync() != Wpf.Ui.Controls.MessageBoxResult.Primary) return;

        // The phone may have disconnected while the question was open.
        if (App.Connection.ConnectedPhone is null) return;
        App.Layout.ReplaceWith(imported);
    }

    private static Task ShowMessageAsync(string title, string message) =>
        new Wpf.Ui.Controls.MessageBox
        {
            Title = title,
            Content = new System.Windows.Controls.TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, MaxWidth = 420 },
            CloseButtonText = "OK",
        }.ShowDialogAsync();

    /// <summary>A phone name like "Pixel 8/Pro" can't go into a file name as is.</summary>
    private static string SafeFileName(string name) =>
        string.Concat(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '-' : c));

    // ---- Rearranging keys: drag and drop, right-click menu, keyboard ----

    private const string DragFormat = "PandaPadKey";
    private Point _dragStart;
    private KeySlot? _dragSlot;

    private static KeySlot? SlotOf(object sender) => (sender as FrameworkElement)?.DataContext as KeySlot;

    private void OnKeyMouseDown(object sender, MouseButtonEventArgs e)
    {
        // Not handled: the click must still select the key.
        _dragStart = e.GetPosition(this);
        // A key on every layer keeps its spot.
        _dragSlot = SlotOf(sender) is { HasButton: true, IsPinned: false } slot ? slot : null;
    }

    private void OnKeyMouseMove(object sender, MouseEventArgs e)
    {
        if (_dragSlot is not { } slot || e.LeftButton != MouseButtonState.Pressed) return;
        var moved = e.GetPosition(this) - _dragStart;
        if (Math.Abs(moved.X) < SystemParameters.MinimumHorizontalDragDistance
            && Math.Abs(moved.Y) < SystemParameters.MinimumVerticalDragDistance) return;

        _dragSlot = null;
        DragDrop.DoDragDrop((DependencyObject)sender, new DataObject(DragFormat, slot.Index), DragDropEffects.Move);
        foreach (var s in App.Layout.Slots) s.IsDropTarget = false;
    }

    private void OnKeyDragEnter(object sender, DragEventArgs e) => OnKeyDragOver(sender, e);

    private void OnKeyDragOver(object sender, DragEventArgs e)
    {
        var valid = e.Data.GetData(DragFormat) is int from && SlotOf(sender) is { IsPinned: false } target && target.Index != from;
        e.Effects = valid ? DragDropEffects.Move : DragDropEffects.None;
        if (SlotOf(sender) is { } slot) slot.IsDropTarget = valid;
        e.Handled = true;
    }

    private void OnKeyDragLeave(object sender, DragEventArgs e)
    {
        if (SlotOf(sender) is { } slot) slot.IsDropTarget = false;
    }

    private void OnKeyDrop(object sender, DragEventArgs e)
    {
        if (SlotOf(sender) is not { } target) return;
        target.IsDropTarget = false;
        if (e.Data.GetData(DragFormat) is int from) App.Layout.MoveOrSwap(from, target.Index);
        e.Handled = true;
    }

    private void OnKeyRightClick(object sender, MouseButtonEventArgs e)
    {
        if (SlotOf(sender) is not { } slot) return;
        App.Layout.SelectedSlot = slot;
        var index = slot.Index;
        var hasKey = slot.HasButton;

        var menu = new ContextMenu();
        menu.Items.Add(Item("Copy", SymbolRegular.Copy24, "Ctrl+C", hasKey, () => App.Layout.Copy(index)));
        menu.Items.Add(Item("Cut", SymbolRegular.Cut24, "Ctrl+X", hasKey, () => App.Layout.Cut(index)));
        menu.Items.Add(Item("Paste", SymbolRegular.ClipboardPaste24, "Ctrl+V", App.Layout.CanPasteAt(index), () => App.Layout.Paste(index)));
        menu.Items.Add(new Separator());
        foreach (var (layer, name) in App.Layout.OtherLayers())
        {
            menu.Items.Add(Item(string.Format(Loc.Instance["MoveToLayer"], name), SymbolRegular.ArrowMove24, null, hasKey && !slot.IsPinned, () =>
            {
                if (!App.Layout.MoveToLayer(index, layer))
                    _ = ShowMessageAsync(Loc.Instance["LayerFullTitle"], string.Format(Loc.Instance["LayerFull"], name));
            }, translate: false));
        }
        menu.Items.Add(Item("RemoveButton", SymbolRegular.Delete24, "Del", hasKey, () => App.Layout.Remove(index)));

        menu.PlacementTarget = (UIElement)sender;
        menu.IsOpen = true;
        e.Handled = true;
    }

    private static System.Windows.Controls.MenuItem Item(string text, SymbolRegular icon, string? shortcut, bool enabled, Action run, bool translate = true)
    {
        var item = new System.Windows.Controls.MenuItem
        {
            Header = translate ? Loc.Instance[text] : text,
            Icon = new SymbolIcon { Symbol = icon },
            InputGestureText = shortcut ?? "",
            IsEnabled = enabled,
        };
        item.Click += (_, _) => run();
        return item;
    }

    private void OnKeyGridKeyDown(object sender, KeyEventArgs e)
    {
        if (App.Layout.SelectedSlot is not { } slot) return;
        var ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
        switch (e.Key)
        {
            case Key.C when ctrl: App.Layout.Copy(slot.Index); break;
            case Key.X when ctrl: App.Layout.Cut(slot.Index); break;
            case Key.V when ctrl: App.Layout.Paste(slot.Index); break;
            case Key.Delete: App.Layout.Remove(slot.Index); break;
            default: return;
        }
        e.Handled = true;
        // The grid's items were rebuilt; keep the keyboard on the grid for the next shortcut.
        KeyGrid.Focus();
    }

    private void OnAddLayer(object sender, RoutedEventArgs e) => App.Layout.AddLayer();

    /// <summary>Deletes the layer being edited, with its keys, after asking.</summary>
    private async void OnDeleteLayer(object sender, RoutedEventArgs e)
    {
        if (!App.Layout.CanDeleteLayer) return;
        var index = App.Layout.LayerIndex;
        var name = App.Layout.LayerNames[index];
        var confirm = new Wpf.Ui.Controls.MessageBox
        {
            Title = string.Format(Loc.Instance["DeleteLayerTitle"], name),
            Content = new System.Windows.Controls.TextBlock { Text = Loc.Instance["DeleteLayerBody"], TextWrapping = TextWrapping.Wrap, MaxWidth = 420 },
            PrimaryButtonText = Loc.Instance["DeleteLayer"],
            PrimaryButtonAppearance = Wpf.Ui.Controls.ControlAppearance.Danger,
            CloseButtonText = Loc.Instance["Cancel"],
        };
        if (await confirm.ShowDialogAsync() != Wpf.Ui.Controls.MessageBoxResult.Primary) return;
        // The layer shown may have changed while the question was open (e.g. the phone disconnected).
        if (App.Layout.LayerIndex != index || App.Layout.LayerNames[index] != name) return;
        App.Layout.DeleteLayer();
    }

    /// <summary>Pro: a layer for an app, picked from the open apps (or by its program file).</summary>
    private async void OnAddAppLayer(object sender, RoutedEventArgs e)
    {
        if (!await ProGate.AllowAsync(this, "ProFeatureAppLayers")) return;
        var picker = new RunningAppWindow { Owner = Window.GetWindow(this) };
        if (picker.ShowDialog() != true || picker.Result is not { } app) return;
        App.Layout.AddAppLayer(app.ProcessName, app.Name);
    }

    /// <summary>
    /// Pro: puts the selected key on every layer, or takes it off the others. The switch shows
    /// what the key is, not the click, so a refused click doesn't leave it flipped.
    /// </summary>
    private async void OnPinClick(object sender, RoutedEventArgs e)
    {
        (sender as ToggleSwitch)?.GetBindingExpression(System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty)?.UpdateTarget();
        if (App.Layout.SelectedSlot is not { HasButton: true } slot) return;
        var index = slot.Index;
        if (slot.IsPinned)
        {
            // Taking a key off is always allowed, also without Pro.
            App.Layout.Unpin(index);
            return;
        }
        if (!await ProGate.AllowAsync(this, "ProFeaturePin")) return;
        if (App.Layout.SelectedSlot != slot) return;
        var used = App.Layout.LayersUsingSpot(index);
        if (used.Count > 0)
        {
            await ShowMessageAsync(Loc.Instance["PinBlockedTitle"], string.Format(Loc.Instance["PinBlocked"], slot.Number, string.Join(", ", used)));
            return;
        }
        App.Layout.Pin(index);
    }

    private void OnAddButton(object sender, RoutedEventArgs e) => App.Layout.SelectedSlot?.AddButton();

    private void OnRemoveButton(object sender, RoutedEventArgs e) => App.Layout.SelectedSlot?.RemoveButton();

    /// <summary>
    /// Gives the selected key a macro: a menu of what it can do (open an app or website, switch
    /// to an app, shortcut, type text, media key, file or folder), then the details. On an empty
    /// key this creates the key. A key's action is set once; to change it, the key is removed and
    /// set up again.
    /// </summary>
    private void OnAddMacro(object sender, RoutedEventArgs e)
    {
        if (App.Layout.SelectedSlot is not { HasAction: false } slot) return;
        MacroMenu.Show((FrameworkElement)sender, async pick =>
        {
            // The key may have changed while a dialog was open.
            if (App.Layout.SelectedSlot != slot || slot.HasAction) return;
            if (!slot.HasButton) slot.AddButton();
            if (pick.App is { } app) await slot.SetAppAsync(app.Name, app.Target);
            else if (pick.Website is { } url) slot.SetWebsite(url);
            else if (pick.Command is { } command) await slot.SetMacroAsync(command, pick.IconSource);
        });
    }

    /// <summary>Opens the label, icon and color of the selected key in their own dialog.</summary>
    private void OnEditLooks(object sender, RoutedEventArgs e)
    {
        if (App.Layout.SelectedSlot is not { HasButton: true } slot) return;
        new LooksWindow(slot) { Owner = Window.GetWindow(this) }.ShowDialog();
    }

}
