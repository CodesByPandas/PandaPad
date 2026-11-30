using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Threading;
using PandaPad.Engine.Layout;
using PandaPad.Engine.Macros;
using Wpf.Ui.Controls;

namespace PandaPad.Services;

/// <summary>
/// Edits the key layout of the connected phone for the Buttons page: layers, the selected key
/// and its look. Each phone has its own layout; every change is saved shortly after to that
/// phone's file (%AppData%\PandaPad\layouts\&lt;phone id&gt;.json).
/// </summary>
public sealed class LayoutEditor : INotifyPropertyChanged
{
    private readonly LayoutStore _store;
    private readonly DispatcherTimer _saveTimer;
    private string? _phoneId;
    private int _layerIndex;
    private KeySlot? _selectedSlot;
    private bool _isLandscape;

    public LayoutEditor(LayoutStore store)
    {
        _store = store;
        // Typing a label changes the layout on every keystroke; save once the typing pauses.
        _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        _saveTimer.Tick += (_, _) =>
        {
            _saveTimer.Stop();
            if (_phoneId is not { } phoneId) return;
            _store.Save(phoneId, Layout);
            Saved?.Invoke(phoneId, Layout);
        };
        Loc.Instance.LanguageChanged += RefreshLayerNames;
        RefreshLayerNames();
        LoadSlots();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Raised after a phone's layout was saved: (phone id, layout). The connection sends it to that phone.</summary>
    public event Action<string, PadLayout>? Saved;

    /// <summary>The phone whose layout is being edited, or null before any phone connected.</summary>
    public string? PhoneId => _phoneId;

    /// <summary>The layout being edited: the phone's own, or an empty one before any phone connected.</summary>
    public PadLayout Layout { get; private set; } = PadLayout.CreateDefault();

    /// <summary>Switches the editor to <paramref name="phoneId"/>'s layout, saving any pending change of the previous phone first.</summary>
    public PadLayout LoadFor(string phoneId)
    {
        if (phoneId == _phoneId) return Layout;
        Flush();
        _phoneId = phoneId;
        Layout = _store.Load(phoneId);
        _layerIndex = 0;
        _selectedSlot = null;
        RefreshLayerNames();
        LoadSlots();
        RaiseLayers();
        RaiseTheme();
        RaiseGrid();
        return Layout;
    }

    /// <summary>
    /// Replaces the current phone's whole setup (keys and theme) with <paramref name="layout"/>,
    /// e.g. an imported file, and saves it right away (which also sends it to the phone).
    /// </summary>
    public void ReplaceWith(PadLayout layout)
    {
        if (_phoneId is not { } phoneId) return;
        _saveTimer.Stop();
        Layout = layout.Normalize();
        _layerIndex = 0;
        _selectedSlot = null;
        RefreshLayerNames();
        LoadSlots();
        RaiseLayers();
        RaiseTheme();
        RaiseGrid();
        _store.Save(phoneId, Layout);
        Saved?.Invoke(phoneId, Layout);
    }

    /// <summary>"Layer 1", "Layer 2", "Layer 3", then the app layers ("App: Microsoft Excel").</summary>
    public ObservableCollection<string> LayerNames { get; } = [];

    public ObservableCollection<KeySlot> Slots { get; } = [];

    /// <summary>The layer being edited: the normal layers first, then the app layers.</summary>
    public int LayerIndex
    {
        get => _layerIndex;
        set
        {
            if (value < 0 || value >= LayerCount || value == _layerIndex) return;
            _layerIndex = value;
            LoadSlots();
            Raise();
            RaiseLayers();
        }
    }

    private int LayerCount => Layout.Layers.Count + Layout.AppLayers.Count;

    private PadLayer LayerAt(int index) =>
        index < Layout.Layers.Count ? Layout.Layers[index] : Layout.AppLayers[index - Layout.Layers.Count];

    private PadLayer Layer => LayerAt(_layerIndex);

    /// <summary>The layer being edited belongs to an app (Pro).</summary>
    public bool IsAppLayer => _layerIndex >= Layout.Layers.Count;

    /// <summary>"Your phone shows this layer while Microsoft Excel is in front…", under the layer list.</summary>
    public string AppLayerHint => Layer.App is { } app ? string.Format(Loc.Instance["AppLayerHint"], app.Name) : "";

    /// <summary>An app layer can always go; one normal layer must stay.</summary>
    public bool CanDeleteLayer => IsAppLayer || Layout.Layers.Count > 1;

    public bool CanAddLayer => Layout.Layers.Count < PadLayout.MaxLayers;

    public bool CanAddAppLayer => Layout.AppLayers.Count < PadLayout.MaxAppLayers;

    /// <summary>
    /// Adds a layer for an app (by process name, as "Switch to an app" picks it) and opens it.
    /// If the app has one already, that one is opened. False when there's no room for another.
    /// </summary>
    public bool AddAppLayer(string process, string name)
    {
        var existing = Layout.AppLayers.FindIndex(l => string.Equals(l.App?.Process, process, StringComparison.OrdinalIgnoreCase));
        if (existing >= 0)
        {
            LayerIndex = Layout.Layers.Count + existing;
            return true;
        }
        if (!CanAddAppLayer) return false;
        var layer = PadLayer.CreateEmpty(Layout.SlotCount);
        layer.App = new LayerApp { Process = process, Name = string.IsNullOrWhiteSpace(name) ? process : name.Trim() };
        Layout.AppLayers.Add(layer);
        _layerIndex = LayerCount - 1;
        RefreshLayerNames();
        LoadSlots();
        RaiseLayers();
        Changed();
        return true;
    }

    // ---- Mobile theme (saved with the phone's layout) ----

    /// <summary>The phone is light or dark like this PC.</summary>
    public bool FollowDesktopTheme
    {
        get => Layout.Theme.Mode != PadTheme.Custom;
        set
        {
            if (value == FollowDesktopTheme) return;
            Layout.Theme.Mode = value ? PadTheme.FollowDesktop : PadTheme.Custom;
            RaiseTheme();
            Changed();
        }
    }

    /// <summary>The other radio button of <see cref="FollowDesktopTheme"/>.</summary>
    public bool UseCustomBackground
    {
        get => !FollowDesktopTheme;
        set => FollowDesktopTheme = !value;
    }

    /// <summary>The custom background as "#RRGGBB"; invalid text is ignored.</summary>
    public string BackgroundHex
    {
        get => Layout.Theme.Background;
        set
        {
            var hex = (value ?? "").Trim().ToUpperInvariant();
            if (!hex.StartsWith('#')) hex = "#" + hex;
            if (!PadTheme.IsHexColor(hex))
            {
                RaiseTheme(); // put the last valid value back in the box
                return;
            }
            Layout.Theme.Background = hex;
            Layout.Theme.Mode = PadTheme.Custom;
            RaiseTheme();
            Changed();
        }
    }

    /// <summary>The phone's background as it will look, for the preview.</summary>
    public Brush PreviewBackground => FollowDesktopTheme
        ? KeyCatalog.BrushOf(BrandTheme.IsDark ? "#1E1E1E" : "#DDDDDD")
        : KeyCatalog.BrushOf(BackgroundHex);

    public Brush PreviewForeground => FollowDesktopTheme
        ? (BrandTheme.IsDark ? Brushes.White : Brushes.Black)
        : KeyCatalog.TextOn(BackgroundHex);

    /// <summary>Re-reads the theme bindings, e.g. after Windows switched light/dark.</summary>
    public void RaiseTheme()
    {
        Raise(nameof(FollowDesktopTheme));
        Raise(nameof(UseCustomBackground));
        Raise(nameof(BackgroundHex));
        Raise(nameof(PreviewBackground));
        Raise(nameof(PreviewForeground));
    }

    /// <summary>
    /// Shows the grid the way the phone is held: upright, or sideways with columns and rows
    /// swapped (3×4 becomes 4×3). Set when the phone turns.
    /// </summary>
    public bool IsLandscape
    {
        get => _isLandscape;
        set
        {
            _isLandscape = value;
            Raise();
            Raise(nameof(Columns));
            Raise(nameof(Rows));
        }
    }

    /// <summary>Columns of the key grid as the phone is held right now.</summary>
    public int Columns => IsLandscape ? Layout.Grid.Rows : Layout.Grid.Columns;

    /// <summary>Rows of the key grid as the phone is held right now.</summary>
    public int Rows => IsLandscape ? Layout.Grid.Columns : Layout.Grid.Rows;

    // ---- Grid size (Pro) ----

    /// <summary>The phone's grid, as it's held upright.</summary>
    public PadGrid Grid => Layout.Grid;

    /// <summary>How many keys <paramref name="grid"/> would remove (see <see cref="PadLayout.KeysOutside"/>).</summary>
    public int KeysOutside(PadGrid grid) => Layout.KeysOutside(grid);

    /// <summary>
    /// Changes the phone's grid. Keys keep their row and column; keys outside the new grid are
    /// removed, so ask first when <see cref="KeysOutside"/> isn't 0.
    /// </summary>
    public void ResizeGrid(PadGrid grid)
    {
        if (grid.Clamped() == Layout.Grid) return;
        Layout.Resize(grid);
        _selectedSlot = null;
        LoadSlots();
        RaiseGrid();
        Changed();
    }

    private void RaiseGrid()
    {
        Raise(nameof(Grid));
        Raise(nameof(Columns));
        Raise(nameof(Rows));
    }

    public KeySlot? SelectedSlot
    {
        get => _selectedSlot;
        set
        {
            _selectedSlot = value;
            Raise();
        }
    }

    /// <summary>Adds a normal layer after the one being edited (or after the last normal one, from an app layer).</summary>
    public void AddLayer()
    {
        if (!CanAddLayer) return;
        var at = IsAppLayer ? Layout.Layers.Count : _layerIndex + 1;
        Layout.Layers.Insert(at, PadLayer.CreateEmpty(Layout.SlotCount));
        // The new entry goes into the list in its place, so the entry selected now stays in the
        // list as it is (renaming it in place would leave the dropdown blank).
        LayerNames.Insert(at, DisplayName(at));
        _layerIndex = at;
        RefreshLayerNames();
        LoadSlots();
        RaiseLayers();
        Changed();
    }

    public void DeleteLayer()
    {
        if (!CanDeleteLayer) return;
        var deleted = _layerIndex;
        // After a delete the editor always goes back to the first layer. The dropdown is moved
        // there before the deleted layer leaves the list: a dropdown whose selected entry is
        // removed shows nothing, even when it's told which entry to show afterwards.
        _layerIndex = 0;
        Raise(nameof(LayerIndex));
        if (deleted >= Layout.Layers.Count) Layout.AppLayers.RemoveAt(deleted - Layout.Layers.Count);
        else Layout.Layers.RemoveAt(deleted);
        RefreshLayerNames();
        LoadSlots();
        RaiseLayers();
        Changed();
    }

    // ---- Keys on every layer (Pro) ----

    /// <summary>The key pinned to spot <paramref name="index"/> on every layer, or null.</summary>
    internal PadButton? PinnedAt(int index) => Layout.Pinned[index];

    /// <summary>
    /// The layers (by name) that have their own key in spot <paramref name="index"/>, other than
    /// the one being edited. A key can only go on every layer when that spot is free everywhere else.
    /// </summary>
    public IReadOnlyList<string> LayersUsingSpot(int index) =>
        Enumerable.Range(0, LayerCount)
            .Where(i => i != _layerIndex && LayerAt(i).Buttons[index] is not null)
            .Select(DisplayName)
            .ToList();

    /// <summary>
    /// Puts the key in spot <paramref name="index"/> on every layer. False (nothing changes) when
    /// another layer has a key in that spot; see <see cref="LayersUsingSpot"/>.
    /// </summary>
    public bool Pin(int index)
    {
        if (!IsSlot(index) || PinnedAt(index) is not null || Layer.Buttons[index] is not { } button) return false;
        if (LayersUsingSpot(index).Count > 0) return false;
        Layout.Pinned[index] = button;
        Layer.Buttons[index] = null;
        Select(index);
        Changed();
        return true;
    }

    /// <summary>Takes a key off the other layers: it stays only on the layer being edited.</summary>
    public void Unpin(int index)
    {
        if (!IsSlot(index) || PinnedAt(index) is not { } button) return;
        // The spot is free on every layer while a key is pinned there; if an imported file says
        // otherwise, this layer's own key keeps the spot and the unpinned one goes to a free one.
        Layout.Pinned[index] = null;
        var spot = Layer.Buttons[index] is null ? index : FreeSpot(Layer);
        if (spot < 0)
        {
            Layout.Pinned[index] = button;
            return;
        }
        Layer.Buttons[spot] = button;
        Select(spot);
        Changed();
    }

    /// <summary>The first spot of <paramref name="layer"/> that is free and not taken by a key on every layer; -1 if none.</summary>
    private int FreeSpot(PadLayer layer)
    {
        for (var i = 0; i < Layout.SlotCount; i++)
            if (layer.Buttons[i] is null && PinnedAt(i) is null) return i;
        return -1;
    }

    // ---- Rearranging keys ----

    /// <summary>The key copied or cut last (a private copy), pasted with <see cref="Paste"/>.</summary>
    private PadButton? _clipboard;

    public bool CanPaste => _clipboard is not null;

    /// <summary>Whether something can be pasted onto spot <paramref name="index"/> (not onto a key on every layer).</summary>
    public bool CanPasteAt(int index) => CanPaste && IsSlot(index) && PinnedAt(index) is null;

    /// <summary>
    /// Drag and drop within the layer: onto an empty spot the key moves there, onto another key
    /// the two swap places. The moved key stays selected.
    /// </summary>
    public void MoveOrSwap(int from, int to)
    {
        // Keys on every layer stay in their spot, and their spot stays theirs.
        if (from == to || !IsSlot(from) || !IsSlot(to) || Layer.Buttons[from] is null
            || PinnedAt(from) is not null || PinnedAt(to) is not null) return;
        (Layer.Buttons[from], Layer.Buttons[to]) = (Layer.Buttons[to], Layer.Buttons[from]);
        Select(to);
        Changed();
    }

    public void Copy(int index)
    {
        if (IsSlot(index) && (PinnedAt(index) ?? Layer.Buttons[index]) is { } button)
        {
            _clipboard = Clone(button);
            Raise(nameof(CanPaste));
        }
    }

    public void Cut(int index)
    {
        if (!IsSlot(index) || (PinnedAt(index) ?? Layer.Buttons[index]) is null) return;
        Copy(index);
        if (PinnedAt(index) is not null) Layout.Pinned[index] = null;
        else Layer.Buttons[index] = null;
        Select(index);
        Changed();
    }

    /// <summary>Puts a copy of the clipboard key at <paramref name="index"/>, replacing what's there. Can be pasted again.</summary>
    public void Paste(int index)
    {
        if (!CanPasteAt(index)) return;
        Layer.Buttons[index] = Clone(_clipboard!);
        Select(index);
        Changed();
    }

    /// <summary>Removes the key; a key on every layer goes from all layers.</summary>
    public void Remove(int index)
    {
        if (!IsSlot(index) || (PinnedAt(index) ?? Layer.Buttons[index]) is null) return;
        if (PinnedAt(index) is not null) Layout.Pinned[index] = null;
        else Layer.Buttons[index] = null;
        Select(index);
        Changed();
    }

    /// <summary>
    /// Moves a key to another layer: to the same spot if it's free there, otherwise to the first
    /// free one. False when that layer has no free spot (nothing changes then).
    /// </summary>
    public bool MoveToLayer(int index, int targetLayer)
    {
        if (!IsSlot(index) || targetLayer == _layerIndex || targetLayer < 0 || targetLayer >= LayerCount) return false;
        if (PinnedAt(index) is not null || Layer.Buttons[index] is not { } button) return false;
        var target = LayerAt(targetLayer);
        var spot = target.Buttons[index] is null ? index : FreeSpot(target);
        if (spot < 0) return false;
        target.Buttons[spot] = button;
        Layer.Buttons[index] = null;
        Select(index);
        Changed();
        return true;
    }

    /// <summary>The other layers by name ("Layer 2", "App: Microsoft Excel"), for the "Move to" menu.</summary>
    public IEnumerable<(int Index, string Name)> OtherLayers() =>
        Enumerable.Range(0, LayerCount).Where(i => i != _layerIndex).Select(i => (i, DisplayName(i)));

    private bool IsSlot(int index) => index >= 0 && index < Layout.SlotCount;

    /// <summary>A separate copy, so editing a pasted key never changes the original.</summary>
    private static PadButton Clone(PadButton button) =>
        JsonSerializer.Deserialize<PadButton>(JsonSerializer.Serialize(button))!;

    private void Select(int index)
    {
        _selectedSlot = null;
        LoadSlots();
        SelectedSlot = Slots[index];
    }

    internal void Changed()
    {
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    /// <summary>Saves now if a change is still waiting (e.g. when the app quits).</summary>
    public void Flush()
    {
        if (!_saveTimer.IsEnabled) return;
        _saveTimer.Stop();
        if (_phoneId is { } phoneId) _store.Save(phoneId, Layout);
    }

    private string DisplayName(int index) => LayerAt(index).App is { } app
        ? string.Format(Loc.Instance["AppLayerItem"], app.Name)
        : string.Format(Loc.Instance["LayerDefault"], index + 1);

    /// <summary>
    /// Brings the layer list up to date in place. Clearing and refilling it would make the layer
    /// dropdown drop its selection and show nothing.
    /// </summary>
    private void RefreshLayerNames()
    {
        var count = LayerCount;
        while (LayerNames.Count > count) LayerNames.RemoveAt(LayerNames.Count - 1);
        for (var i = 0; i < count; i++)
        {
            var name = DisplayName(i);
            if (i == LayerNames.Count) LayerNames.Add(name);
            else if (LayerNames[i] != name) LayerNames[i] = name;
        }
        Raise(nameof(LayerIndex));
        // Removing the selected entry still clears the dropdown's selection; put it back once the
        // dropdown has processed the change.
        Dispatcher.CurrentDispatcher.BeginInvoke(() => Raise(nameof(LayerIndex)), DispatcherPriority.Background);
    }

    private void LoadSlots()
    {
        Slots.Clear();
        for (var i = 0; i < Layout.SlotCount; i++) Slots.Add(new KeySlot(this, Layer, i));
        // After a smaller grid, the key that was selected may be gone.
        var selected = _selectedSlot is { Index: var index } && index < Slots.Count ? index : 0;
        Raise(nameof(IsAppLayer));
        Raise(nameof(AppLayerHint));
        SelectedSlot = Slots[selected];
    }

    private void RaiseLayers()
    {
        Raise(nameof(LayerIndex));
        Raise(nameof(CanDeleteLayer));
        Raise(nameof(CanAddLayer));
        Raise(nameof(CanAddAppLayer));
        Raise(nameof(IsAppLayer));
        Raise(nameof(AppLayerHint));
    }

    private void Raise([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

/// <summary>One key slot of the current layer, as shown in the grid and edited in the side panel.</summary>
public sealed class KeySlot : INotifyPropertyChanged
{
    private readonly LayoutEditor _editor;
    private readonly PadLayer _layer;

    internal KeySlot(LayoutEditor editor, PadLayer layer, int index)
    {
        _editor = editor;
        _layer = layer;
        Index = index;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public int Index { get; }

    public int Number => Index + 1;

    /// <summary>A key on every layer shows (and is edited) in its spot on each layer.</summary>
    private PadButton? Button => _editor.PinnedAt(Index) ?? _layer.Buttons[Index];

    public bool HasButton => Button is not null;

    /// <summary>The key is on every layer (Pro).</summary>
    public bool IsPinned => _editor.PinnedAt(Index) is not null;

    private bool _isDropTarget;

    /// <summary>A dragged key is over this one: it lights up to show where the key will go.</summary>
    public bool IsDropTarget
    {
        get => _isDropTarget;
        set
        {
            if (_isDropTarget == value) return;
            _isDropTarget = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsDropTarget)));
        }
    }

    public string Label
    {
        get => Button?.Label ?? "";
        set
        {
            // Bindings write values back when a key is shown; only a real change is saved.
            if ((value ?? "") == Label) return;
            Edit(b => b.Label = value ?? "");
        }
    }

    /// <summary>Picking an icon from the list replaces an app's picture.</summary>
    public string Icon
    {
        get => Button?.Icon ?? "";
        set
        {
            // The icon list clears its selection while switching keys; that must not erase anything.
            // An app key keeps the app's icon.
            if (string.IsNullOrEmpty(value) || UsesAppIcon || (value == Icon && !HasImage)) return;
            Edit(b =>
            {
                b.Icon = value;
                b.Image = null;
            });
        }
    }

    /// <summary>The app's icon (or another picture), shown instead of <see cref="Icon"/>.</summary>
    public ImageSource? Image => AppCatalog.FromBase64(Button?.Image);

    public bool HasImage => !string.IsNullOrEmpty(Button?.Image);

    /// <summary>True when the key should show the symbol icon (no picture).</summary>
    public bool ShowsSymbol => !HasImage && HasIcon;

    public bool HasAction => Button?.Action is not null;

    public bool OpensApp => Button?.Action?.Type == PadAction.OpenApp;

    public bool OpensWebsite => Button?.Action?.Type == PadAction.OpenUrl;

    public bool RunsMacro => Button?.Action is { Type: PadAction.RunMacro, Command: not null };

    /// <summary>The key panel shows the macro's symbol, unless the key has the app's picture (switch to app).</summary>
    public bool ShowsMacroSymbol => RunsMacro && !HasImage;

    /// <summary>The macro's icon in the key panel ("Action").</summary>
    public SymbolRegular MacroSymbol => Button?.Action?.Command is { } command ? MacroTexts.SymbolOf(command) : SymbolRegular.Empty;

    /// <summary>"Opens Spotify" / "Opens youtube.com" / "Press Ctrl+N", for the key panel.</summary>
    public string ActionText => Button?.Action switch
    {
        null => Loc.Instance["NoAction"],
        { Type: PadAction.RunMacro, Command: { } command } => MacroTexts.TitleOf(command),
        var action => string.Format(Loc.Instance["OpensApp"], action.Name),
    };

    /// <summary>A second line under the action: a website's full address, a macro's file path.</summary>
    public string? ActionDetail => Button?.Action switch
    {
        { Type: PadAction.OpenUrl } website => website.Target,
        { Type: PadAction.RunMacro, Command: { } command } => MacroTexts.DetailOf(command),
        _ => null,
    };

    public bool HasActionDetail => ActionDetail is not null;

    /// <summary>
    /// Keys that open or switch to an app always show that app's icon: only the label and color
    /// can be changed.
    /// </summary>
    public bool UsesAppIcon => OpensApp || Button?.Action?.Command?.Type == MacroCommand.SwitchToApp;

    public bool CanChangeIcon => HasButton && !UsesAppIcon;

    /// <summary>
    /// Makes the key open <paramref name="target"/>, shows that app's icon on it, and names the
    /// key after the app if it has no label yet.
    /// </summary>
    public async Task SetAppAsync(string name, string target)
    {
        if (Button is not { } button) return;
        button.Action = new PadAction { Type = PadAction.OpenApp, Target = target, Name = name };
        button.Image = await AppCatalog.IconPngBase64Async(target);
        if (button.Label.Length == 0) button.Label = name.Length > 24 ? name[..24] : name;
        RaiseAll();
        _editor.Changed();
    }

    /// <summary>
    /// Makes the key open a web page. The key shows the globe icon (no picture, so nothing is
    /// fetched from the internet) and, if it has no label yet, the site's name.
    /// </summary>
    public void SetWebsite(Uri url)
    {
        if (Button is not { } button) return;
        var name = WebAddress.ShortName(url);
        button.Action = new PadAction { Type = PadAction.OpenUrl, Target = url.AbsoluteUri, Name = name };
        button.Image = null;
        button.Icon = "web";
        if (button.Label.Length == 0) button.Label = name.Length > 24 ? name[..24] : name;
        RaiseAll();
        _editor.Changed();
    }

    /// <summary>
    /// Makes the key run a macro: a shortcut, typed text, a media key… The key gets a matching
    /// icon (keyboard, play…), or the picture of <paramref name="iconSource"/> (e.g. the program
    /// of the app a "switch to" key brings up), and, if it has no label yet, a short one
    /// ("Ctrl+N", "Outlook").
    /// </summary>
    public async Task SetMacroAsync(MacroCommand command, string? iconSource = null)
    {
        if (Button is not { } button) return;
        button.Action = new PadAction { Type = PadAction.RunMacro, Command = command };
        button.Image = iconSource is null ? null : await AppCatalog.IconPngBase64Async(iconSource);
        button.Icon = MacroTexts.IconKeyOf(command);
        var label = MacroTexts.LabelOf(command);
        if (button.Label.Length == 0) button.Label = label.Length > 24 ? label[..24] : label;
        RaiseAll();
        _editor.Changed();
    }

    /// <summary>
    /// Puts the app's icon back on an "open app" key that lost it (keys set up before the icon
    /// was locked could pick another icon).
    /// </summary>
    public async Task RestoreAppIconAsync()
    {
        if (!OpensApp || HasImage || Button is not { Action: { } action } button) return;
        button.Image = await AppCatalog.IconPngBase64Async(action.Target);
        if (button.Image is null) return;
        RaiseAll();
        _editor.Changed();
    }


    /// <summary>"" = the phone's default key color (stored as null), so the color list can select it.</summary>
    public string ColorHex
    {
        get => Button?.Color ?? "";
        set
        {
            // The color list re-selects the key's color when it's shown; that isn't a change.
            if ((value ?? "") == ColorHex) return;
            Edit(b => b.Color = string.IsNullOrEmpty(value) ? null : value);
        }
    }

    public bool HasColor => ColorHex.Length > 0;

    public string Title => string.Format(Loc.Instance["KeyNumber"], Number);

    public SymbolRegular Symbol => KeyCatalog.SymbolOf(Icon);

    public bool HasIcon => Symbol != SymbolRegular.Empty;

    /// <summary>Null means the theme's own key color (set in XAML).</summary>
    public Brush? Background => HasColor ? KeyCatalog.BrushOf(ColorHex) : null;

    public Brush? Foreground => HasColor ? KeyCatalog.TextOn(ColorHex) : null;

    public void AddButton()
    {
        _layer.Buttons[Index] = new PadButton { Icon = "lightning" };
        RaiseAll();
        _editor.Changed();
    }

    public void RemoveButton() => _editor.Remove(Index);

    private void Edit(Action<PadButton> change)
    {
        if (Button is not { } button) return;
        change(button);
        RaiseAll();
        _editor.Changed();
    }

    private void RaiseAll() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
}
