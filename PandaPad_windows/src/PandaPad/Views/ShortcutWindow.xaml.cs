using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using Wpf.Ui.Controls;

namespace PandaPad.Views;

/// <summary>Records a key combination for a "Press shortcut" step.</summary>
public partial class ShortcutWindow : FluentWindow
{
    // Virtual-key codes of the modifiers, in the order they're pressed and shown.
    private const int VkWin = 0x5B;
    private const int VkCtrl = 0x11;
    private const int VkAlt = 0x12;
    private const int VkShift = 0x10;

    /// <summary>The main key (not a modifier), or null until one was pressed.</summary>
    private int? _key;

    public ShortcutWindow(IReadOnlyList<int>? current = null)
    {
        InitializeComponent();
        if (current is not null)
        {
            WinBox.IsChecked = current.Contains(VkWin);
            CtrlBox.IsChecked = current.Contains(VkCtrl);
            AltBox.IsChecked = current.Contains(VkAlt);
            ShiftBox.IsChecked = current.Contains(VkShift);
            _key = current.Where(k => !IsModifier(k)).Select(k => (int?)k).LastOrDefault();
        }
        Loaded += (_, _) => KeyBox.Focus();
        Refresh();
    }

    /// <summary>(virtual-key codes, modifiers first; display text like "Ctrl+Shift+N"), after the window returns true.</summary>
    public (List<int> Keys, string Text)? Result { get; private set; }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        // Alt combinations arrive as "System", IME keys as "ImeProcessed".
        var key = e.Key switch
        {
            Key.System => e.SystemKey,
            Key.ImeProcessed => e.ImeProcessedKey,
            _ => e.Key,
        };
        e.Handled = true;
        var vk = KeyInterop.VirtualKeyFromKey(key);
        var modifiers = Keyboard.Modifiers;
        CtrlBox.IsChecked = (modifiers & ModifierKeys.Control) != 0;
        AltBox.IsChecked = (modifiers & ModifierKeys.Alt) != 0;
        ShiftBox.IsChecked = (modifiers & ModifierKeys.Shift) != 0;
        if ((modifiers & ModifierKeys.Windows) != 0) WinBox.IsChecked = true;
        if (vk != 0 && !IsModifier(vk) && key is not (Key.LWin or Key.RWin)) _key = vk;
        Refresh();
    }

    private void OnModifierClick(object sender, RoutedEventArgs e)
    {
        Refresh();
        KeyBox.Focus();
    }

    private List<int> Keys()
    {
        var keys = new List<int>();
        if (WinBox.IsChecked == true) keys.Add(VkWin);
        if (CtrlBox.IsChecked == true) keys.Add(VkCtrl);
        if (AltBox.IsChecked == true) keys.Add(VkAlt);
        if (ShiftBox.IsChecked == true) keys.Add(VkShift);
        if (_key is { } key) keys.Add(key);
        return keys;
    }

    private void Refresh()
    {
        var text = Describe(Keys());
        Preview.Text = _key is null ? "" : text;
        KeyBox.Text = _key is { } key ? NameOf(key) : "";
        OkButton.IsEnabled = _key is not null;
    }

    private void OnOk(object sender, RoutedEventArgs e)
    {
        if (_key is null) return;
        var keys = Keys();
        Result = (keys, Describe(keys));
        DialogResult = true;
    }

    private void OnCancel(object sender, RoutedEventArgs e) => DialogResult = false;

    private static bool IsModifier(int vk) => vk is VkWin or 0x5C or VkCtrl or VkAlt or VkShift or (>= 0xA0 and <= 0xA5);

    /// <summary>"Win+Shift+S".</summary>
    public static string Describe(IReadOnlyList<int> keys) => string.Join("+", keys.Select(NameOf));

    /// <summary>A key's name as printed on the keyboard ("N", "F5", "Del", "-").</summary>
    public static string NameOf(int vk)
    {
        switch (vk)
        {
            case VkWin: return "Win";
            case VkCtrl: return "Ctrl";
            case VkAlt: return "Alt";
            case VkShift: return "Shift";
        }
        var key = KeyInterop.KeyFromVirtualKey(vk);
        var name = key switch
        {
            >= Key.D0 and <= Key.D9 => ((char)('0' + (key - Key.D0))).ToString(),
            >= Key.NumPad0 and <= Key.NumPad9 => "Num " + (key - Key.NumPad0),
            Key.Return => "Enter",
            Key.Escape => "Esc",
            Key.Back => "Backspace",
            Key.Delete => "Del",
            Key.Insert => "Ins",
            Key.Prior => "Page Up",
            Key.Next => "Page Down",
            Key.Snapshot => "Print Screen",
            Key.Space => "Space",
            Key.Left => "←",
            Key.Right => "→",
            Key.Up => "↑",
            Key.Down => "↓",
            Key.Multiply => "Num *",
            Key.Add => "Num +",
            Key.Subtract => "Num -",
            Key.Divide => "Num /",
            Key.Decimal => "Num .",
            _ => null,
        };
        if (name is not null) return name;
        // Punctuation keys: the character they type on this keyboard layout.
        var c = MapVirtualKey((uint)vk, 2) & 0x7FFF;
        if (c > 32) return ((char)c).ToString().ToUpperInvariant();
        return key == Key.None ? $"#{vk}" : key.ToString();
    }

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKey(uint code, uint mapType);
}
