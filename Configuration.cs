using System.Collections.Generic;
using System.Linq;
using Dalamud.Configuration;
using Dalamud.Game.ClientState.Keys;

namespace MouseShortcuts;

public class Configuration : IPluginConfiguration {
    public int Version { get; set; } = 1;

    public List<Shortcut>? Shortcuts;
    public bool QuickSell;

    public void AddDefaultShortcuts() {
        if (Shortcuts != null) return;

        Shortcuts = [new Shortcut()];
        if (QuickSell) Shortcuts.Add(new Shortcut { Action = ShortcutAction.Sell, Button = VirtualKey.RBUTTON });
        Shortcuts.Add(new Shortcut { Action = ShortcutAction.Split, Modifiers = ModifierKeys.Shift, Button = VirtualKey.RBUTTON });
    }

    public bool IsConflicting(Shortcut shortcut) =>
        shortcut.HeldKey == shortcut.Button || Shortcuts!.Any(other => other != shortcut && other.UsesSameInput(shortcut));

    public Shortcut? FindHeldShortcut(VirtualKey button) {
        var matches = Shortcuts!.Where(s => s.Button == button && s.IsModifierHeld() && !IsConflicting(s)).Take(2).ToList();
        return matches.Count == 1 ? matches[0] : null;
    }
}
