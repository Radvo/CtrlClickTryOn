using System;
using Dalamud.Game.ClientState.Keys;

namespace MouseShortcuts;

public enum ShortcutAction {
    TryOn,
    Sell,
    Split,
    Store,
    Discard,
    Use,
}

[Flags]
public enum ModifierKeys {
    None = 0,
    Ctrl = 1 << 0,
    Shift = 1 << 1,
    Alt = 1 << 2,
}

public class Shortcut {
    public ShortcutAction Action = ShortcutAction.TryOn;
    public ModifierKeys Modifiers = ModifierKeys.Ctrl;
    public VirtualKey HeldKey = VirtualKey.NO_KEY;
    public VirtualKey Button = VirtualKey.LBUTTON;

    public bool UsesHeldKey() => HeldKey != VirtualKey.NO_KEY;

    public bool IsModifierHeld() => UsesHeldKey()
        ? Keys.IsDown(HeldKey) && Keys.HeldModifiers == ModifierKeys.None
        : Modifiers != ModifierKeys.None && Keys.HeldModifiers == Modifiers;

    public bool UsesSameInput(Shortcut other) =>
        Button == other.Button && HeldKey == other.HeldKey && (UsesHeldKey() || Modifiers == other.Modifiers);
}
