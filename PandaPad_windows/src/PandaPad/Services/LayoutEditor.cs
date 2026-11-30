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
        _store.Save(phoneId, Layout);
        Saved?.Invoke(phoneId, Layout);
    }

    /// <summary>"Layer 1", "Layer 2", "Layer 3".</summary>
    public ObservableCollection<string> LayerNames { get; } = [];

    public ObservableCollection<KeySlot> Slots { get; } = [];

    public int LayerIndex
    {
        get => _layerIndex;
        set
        {
            if (value < 0 || value >= Layout.Layers.Count || value == _layerIndex) return;
            _layerIndex = value;
            LoadSlots();
            Raise();
        }
    }

    private PadLayer Layer => Layout.Layers[_layerIndex];

    public bool CanDeleteLayer => Layout.Layers.Count > 1;

    public bool CanAddLayer => Layout.Layers.Count < PadLayout.MaxLayers;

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

    /// <summary>Shows the grid the way the phone is held: sideways (4×3) or upright (3×4). Set when the phone turns.</summary>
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

    public int Columns => IsLandscape ? 4 : 3;

    public int Rows => IsLandscape ? 3 : 4;

    public KeySlot? SelectedSlot
    {
        get => _selectedSlot;
        set
        {
            _selectedSlot = value;
            Raise();
        }
    }

    public void AddLayer()
    {
        if (!CanAddLayer) return;
        Layout.Layers.Insert(_layerIndex + 1, PadLayer.CreateEmpty(""));
        RefreshLayerNames();
        _layerIndex++;
        LoadSlots();
        RaiseLayers();
        Changed();
    }

    public void DeleteLayer()
    {
        if (!CanDeleteLayer) return;
        Layout.Layers.RemoveAt(_layerIndex);
        _layerIndex = Math.Min(_layerIndex, Layout.Layers.Count - 1);
        RefreshLayerNames();
        LoadSlots();
        RaiseLayers();
        Changed();
    }

    // ---- Rearranging keys ----

    /// <summary>The key copied or cut last (a private copy), pasted with <see cref="Paste"/>.</summary>
    private PadButton? _clipboard;

    public bool CanPaste => _clipboard is not null;

    /// <summary>
    /// Drag and drop within the layer: onto an empty spot the key moves there, onto another key
    /// the two swap places. The moved key stays selected.
    /// </summary>
    public void MoveOrSwap(int from, int to)
    {
        if (from == to || !IsSlot(from) || !IsSlot(to) || Layer.Buttons[from] is null) return;
        (Layer.Buttons[from], Layer.Buttons[to]) = (Layer.Buttons[to], Layer.Buttons[from]);
        Select(to);
        Changed();
    }

    public void Copy(int index)
    {
        if (IsSlot(index) && Layer.Buttons[index] is { } button)
        {
            _clipboard = Clone(button);
            Raise(nameof(CanPaste));
        }
    }

    public void Cut(int index)
    {
        if (!IsSlot(index) || Layer.Buttons[index] is null) return;
        Copy(index);
        Layer.Buttons[index] = null;
        Select(index);
        Changed();
    }

    /// <summary>Puts a copy of the clipboard key at <paramref name="index"/>, replacing what's there. Can be pasted again.</summary>
    public void Paste(int index)
    {
        if (!IsSlot(index) || _clipboard is null) return;
        Layer.Buttons[index] = Clone(_clipboard);
        Select(index);
        Changed();
    }

    public void Remove(int index)
    {
        if (!IsSlot(index) || Layer.Buttons[index] is null) return;
        Layer.Buttons[index] = null;
        Select(index);
        Changed();
    }

    /// <summary>
    /// Moves a key to another layer: to the same spot if it's free there, otherwise to the first
    /// free one. False when that layer has no free spot (nothing changes then).
    /// </summary>
    public bool MoveToLayer(int index, int targetLayer)
    {
        if (!IsSlot(index) || targetLayer == _layerIndex || targetLayer < 0 || targetLayer >= Layout.Layers.Count) return false;
        if (Layer.Buttons[index] is not { } button) return false;
        var target = Layout.Layers[targetLayer].Buttons;
        var spot = target[index] is null ? index : target.IndexOf(null);
        if (spot < 0) return false;
        target[spot] = button;
        Layer.Buttons[index] = null;
        Select(index);
        Changed();
        return true;
    }

    /// <summary>"Layer N" for the other layers, for the "Move to" menu.</summary>
    public IEnumerable<(int Index, string Name)> OtherLayers() =>
        Enumerable.Range(0, Layout.Layers.Count).Where(i => i != _layerIndex).Select(i => (i, DisplayName(i)));

    private static bool IsSlot(int index) => index is >= 0 and < PadLayout.SlotsPerLayer;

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

    private static string DisplayName(int index) => string.Format(Loc.Instance["LayerDefault"], index + 1);

    /// <summary>
    /// Brings the layer list up to date in place. Clearing and refilling it would make the layer
    /// dropdown drop its selection and show nothing.
    /// </summary>
    private void RefreshLayerNames()
    {
        var count = Layout.Layers.Count;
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
        var selected = _selectedSlot?.Index ?? 0;
        Slots.Clear();
        for (var i = 0; i < PadLayout.SlotsPerLayer; i++) Slots.Add(new KeySlot(this, Layer, i));
        SelectedSlot = Slots[selected];
    }

    private void RaiseLayers()
    {
        Raise(nameof(LayerIndex));
        Raise(nameof(CanDeleteLayer));
        Raise(nameof(CanAddLayer));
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

    private PadButton? Button => _layer.Buttons[Index];

    public bool HasButton => Button is not null;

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

    public void RemoveButton()
    {
        _layer.Buttons[Index] = null;
        RaiseAll();
        _editor.Changed();
    }

    private void Edit(Action<PadButton> change)
    {
        if (Button is not { } button) return;
        change(button);
        RaiseAll();
        _editor.Changed();
    }

    private void RaiseAll() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
}
