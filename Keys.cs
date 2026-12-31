using System.Runtime.InteropServices;
using Dalamud.Game.ClientState.Keys;

namespace MouseShortcuts;

internal static partial class Keys {
    public static ModifierKeys HeldModifiers {
        get {
            var modifiers = ModifierKeys.None;
            if (IsDown(VirtualKey.CONTROL)) modifiers |= ModifierKeys.Ctrl;
            if (IsDown(VirtualKey.SHIFT)) modifiers |= ModifierKeys.Shift;
            if (IsDown(VirtualKey.MENU)) modifiers |= ModifierKeys.Alt;
            return modifiers;
        }
    }

    public static bool IsDown(VirtualKey key) => (GetKeyState((int)key) & 0x8000) != 0;

    public static bool IsMouseButton(VirtualKey key) =>
        key is VirtualKey.LBUTTON or VirtualKey.RBUTTON or VirtualKey.MBUTTON or VirtualKey.XBUTTON1 or VirtualKey.XBUTTON2;

    [LibraryImport("user32.dll")]
    private static partial short GetKeyState(int virtualKey);
}
