using System.Runtime.InteropServices;
using Dalamud.Game.ClientState.Keys;

namespace MouseShortcuts;

internal static partial class Modifiers {
    public static bool IsOnlyCtrlHeld => IsKeyDown(VirtualKey.CONTROL) && !IsKeyDown(VirtualKey.SHIFT) && !IsKeyDown(VirtualKey.MENU);

    public static bool IsOnlyShiftHeld => IsKeyDown(VirtualKey.SHIFT) && !IsKeyDown(VirtualKey.CONTROL) && !IsKeyDown(VirtualKey.MENU);

    private static bool IsKeyDown(VirtualKey key) => (GetKeyState((int)key) & 0x8000) != 0;

    [LibraryImport("user32.dll")]
    private static partial short GetKeyState(int virtualKey);
}
