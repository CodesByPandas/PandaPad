using System.Runtime.InteropServices;

namespace PandaPad.Engine.Commands;

/// <summary>
/// Presses keys as if typed on this PC's keyboard (Windows SendInput). The keys go to whatever
/// app is in front.
/// </summary>
public static class Keyboard
{
    /// <summary>
    /// Presses a combination: all keys down in order, then up in reverse ("Ctrl+Shift+M" =
    /// Ctrl, Shift, M down; M, Shift, Ctrl up). <paramref name="keys"/> are virtual-key codes.
    /// </summary>
    public static bool PressShortcut(IReadOnlyList<int> keys)
    {
        if (keys.Count == 0) return false;
        // Windows ignores a Win+L sent by a program (only the real keyboard may lock the PC that
        // way), so lock it the official way instead.
        if (IsLockShortcut(keys)) return LockWorkStation();
        var inputs = new List<Input>(keys.Count * 2);
        foreach (var key in keys) inputs.Add(KeyInput(key, up: false));
        for (var i = keys.Count - 1; i >= 0; i--) inputs.Add(KeyInput(keys[i], up: true));
        return Send(inputs);
    }

    /// <summary>
    /// Types <paramref name="text"/> character by character, in any language (sent as Unicode,
    /// so it doesn't depend on the keyboard layout). New lines press Enter, tabs press Tab.
    /// </summary>
    public static bool TypeText(string text, CancellationToken cancel = default)
    {
        const int chunk = 20;
        var inputs = new List<Input>();
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c == '\r') continue;
            if (c == '\n') AddKey(inputs, VkReturn);
            else if (c == '\t') AddKey(inputs, VkTab);
            else
            {
                inputs.Add(CharInput(c, up: false));
                inputs.Add(CharInput(c, up: true));
            }

            // Send in small pieces with a short pause: some apps drop characters that arrive too fast.
            if (inputs.Count >= chunk * 2 || i == text.Length - 1)
            {
                if (cancel.IsCancellationRequested || !Send(inputs)) return false;
                inputs.Clear();
                Thread.Sleep(15);
            }
        }
        return true;
    }

    /// <summary>Presses a media or volume key (see <see cref="Macros.MacroStep.MediaKeys"/>).</summary>
    public static bool PressMedia(string mediaKey)
    {
        int? vk = mediaKey switch
        {
            "playPause" => 0xB3,
            "next" => 0xB0,
            "previous" => 0xB1,
            "volumeUp" => 0xAF,
            "volumeDown" => 0xAE,
            "mute" => 0xAD,
            _ => null,
        };
        if (vk is not { } key) return false;
        var inputs = new List<Input>();
        AddKey(inputs, key);
        return Send(inputs);
    }

    /// <summary>
    /// A harmless input event (a mouse "move" by 0 pixels). Windows only lets the app that got the
    /// last input bring another app to the front; this makes PandaPad that app.
    /// </summary>
    internal static void Nudge()
    {
        var input = new Input { Type = InputMouse, Union = new InputUnion { Mouse = new MouseInput { Flags = MouseMove } } };
        SendInput(1, [input], Marshal.SizeOf<Input>());
    }

    /// <summary>Win+L (either Windows key, nothing else held): the "lock the PC" shortcut.</summary>
    internal static bool IsLockShortcut(IReadOnlyList<int> keys) =>
        keys.Count == 2 && keys.Contains(0x4C) && (keys.Contains(0x5B) || keys.Contains(0x5C));

    private const int VkReturn = 0x0D;
    private const int VkTab = 0x09;

    private static void AddKey(List<Input> inputs, int vk)
    {
        inputs.Add(KeyInput(vk, up: false));
        inputs.Add(KeyInput(vk, up: true));
    }

    private static Input KeyInput(int vk, bool up)
    {
        var flags = up ? KeyUp : 0u;
        if (IsExtended(vk)) flags |= ExtendedKey;
        return new Input
        {
            Type = InputKeyboard,
            Union = new InputUnion
            {
                // The scan code as well: some apps read that instead of the virtual key.
                Keyboard = new KeyboardInput { Vk = (ushort)vk, Scan = (ushort)MapVirtualKey((uint)vk, 0), Flags = flags },
            },
        };
    }

    private static Input CharInput(char c, bool up) => new()
    {
        Type = InputKeyboard,
        Union = new InputUnion { Keyboard = new KeyboardInput { Scan = c, Flags = Unicode | (up ? KeyUp : 0u) } },
    };

    /// <summary>Keys that sit apart from the main block (arrows, Home, Del, Win, right Ctrl/Alt…) need the "extended" flag.</summary>
    private static bool IsExtended(int vk) => vk is
        (>= 0x21 and <= 0x28) // Page Up/Down, End, Home, arrows
        or 0x2C or 0x2D or 0x2E // Print Screen, Insert, Delete
        or 0x5B or 0x5C or 0x5D // Win keys, menu key
        or 0x6F or 0x90 // numpad divide, Num Lock
        or 0xA3 or 0xA5 // right Ctrl, right Alt
        or (>= 0xA6 and <= 0xB7); // browser, volume and media keys

    private static bool Send(List<Input> inputs)
    {
        if (inputs.Count == 0) return true;
        var array = inputs.ToArray();
        return SendInput((uint)array.Length, array, Marshal.SizeOf<Input>()) == array.Length;
    }

    private const uint InputMouse = 0;
    private const uint InputKeyboard = 1;
    private const uint ExtendedKey = 0x1;
    private const uint KeyUp = 0x2;
    private const uint Unicode = 0x4;
    private const uint MouseMove = 0x1;

    [StructLayout(LayoutKind.Sequential)]
    private struct Input
    {
        public uint Type;
        public InputUnion Union;
    }

    // The mouse member makes the union the size Windows expects.
    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public MouseInput Mouse;
        [FieldOffset(0)] public KeyboardInput Keyboard;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput
    {
        public int Dx;
        public int Dy;
        public uint MouseData;
        public uint Flags;
        public uint Time;
        public IntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardInput
    {
        public ushort Vk;
        public ushort Scan;
        public uint Flags;
        public uint Time;
        public IntPtr ExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, Input[] inputs, int size);

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKey(uint code, uint mapType);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool LockWorkStation();
}
