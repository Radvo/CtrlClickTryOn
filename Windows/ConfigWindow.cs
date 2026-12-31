using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Keys;
using Dalamud.Interface;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Components;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;

namespace MouseShortcuts.Windows;

internal sealed class ConfigWindow : Window {
    private const int FirstUnsupportedKey = 128;

    private static readonly ModifierKeys[] ModifierChoices = [
        ModifierKeys.Ctrl,
        ModifierKeys.Shift,
        ModifierKeys.Alt,
        ModifierKeys.Ctrl | ModifierKeys.Shift,
        ModifierKeys.Ctrl | ModifierKeys.Alt,
        ModifierKeys.Shift | ModifierKeys.Alt,
        ModifierKeys.Ctrl | ModifierKeys.Shift | ModifierKeys.Alt,
    ];

    private static readonly VirtualKey[] MouseButtons = [VirtualKey.LBUTTON, VirtualKey.RBUTTON, VirtualKey.MBUTTON, VirtualKey.XBUTTON1, VirtualKey.XBUTTON2];

    private static readonly VirtualKey[] BindableKeys = Enum.GetValues<VirtualKey>().Where(IsBindable).Distinct().ToArray();

    private readonly IDalamudPluginInterface pluginInterface;
    private readonly Configuration config;
    private readonly HashSet<VirtualKey> keysHeldBeforeCapture = [];

    private Shortcut? capturing;
    private bool capturingModifier;

    public ConfigWindow(IDalamudPluginInterface pluginInterface, Configuration config) : base("Mouse Shortcuts", ImGuiWindowFlags.AlwaysAutoResize) {
        this.pluginInterface = pluginInterface;
        this.config = config;
    }

    public override void OnClose() => capturing = null;

    public override void Draw() {
        var changed = UpdateKeyCapture();
        Shortcut? removed = null;
        var shortcuts = config.Shortcuts!;

        for (var i = 0; i < shortcuts.Count; i++) {
            var shortcut = shortcuts[i];
            using var id = ImRaii.PushId(i);
            var conflicting = config.IsConflicting(shortcut);
            using var color = ImRaii.PushColor(ImGuiCol.Text, ImGuiColors.DalamudRed, conflicting);

            changed |= DrawAction(shortcut);
            ImGui.SameLine();
            changed |= DrawModifier(shortcut);
            ImGui.SameLine();
            changed |= DrawButton(shortcut);
            ImGui.SameLine();
            if (ImGuiComponents.IconButton(FontAwesomeIcon.Trash)) removed = shortcut;
            if (conflicting) ImGui.Text("Conflicting input. This shortcut is off until it is changed.");
        }

        if (removed != null) {
            shortcuts.Remove(removed);
            if (capturing == removed) capturing = null;
            changed = true;
        }

        if (ImGuiComponents.IconButton(FontAwesomeIcon.Plus)) {
            shortcuts.Add(CreateShortcut());
            changed = true;
        }

        if (capturing != null) ImGui.TextDisabled("Press a key, or Escape to cancel.");

        if (changed) pluginInterface.SavePluginConfig(config);
    }

    private static bool DrawAction(Shortcut shortcut) {
        ImGui.SetNextItemWidth(140 * ImGuiHelpers.GlobalScale);
        using var combo = ImRaii.Combo("##action", GetName(shortcut.Action));
        if (!combo) return false;

        using var color = ImRaii.PushColor(ImGuiCol.Text, ImGuiColors.DalamudWhite);
        var changed = false;
        foreach (var action in Enum.GetValues<ShortcutAction>()) {
            if (!ImGui.Selectable(GetName(action), shortcut.Action == action)) continue;
            shortcut.Action = action;
            if (action != ShortcutAction.TryOn) shortcut.Button = VirtualKey.RBUTTON;
            changed = true;
        }

        return changed;
    }

    private bool DrawModifier(Shortcut shortcut) {
        ImGui.SetNextItemWidth(140 * ImGuiHelpers.GlobalScale);
        using var combo = ImRaii.Combo("##modifier", shortcut.UsesHeldKey() ? $"Hold {shortcut.HeldKey.GetFancyName()}" : GetName(shortcut.Modifiers));
        if (!combo) return false;

        using var color = ImRaii.PushColor(ImGuiCol.Text, ImGuiColors.DalamudWhite);
        var changed = false;
        foreach (var modifiers in ModifierChoices) {
            if (!ImGui.Selectable(GetName(modifiers), !shortcut.UsesHeldKey() && shortcut.Modifiers == modifiers)) continue;
            shortcut.Modifiers = modifiers;
            shortcut.HeldKey = VirtualKey.NO_KEY;
            changed = true;
        }

        if (ImGui.Selectable("Custom key...", shortcut.UsesHeldKey())) StartKeyCapture(shortcut, true);
        return changed;
    }

    private bool DrawButton(Shortcut shortcut) {
        ImGui.SetNextItemWidth(140 * ImGuiHelpers.GlobalScale);
        using var combo = ImRaii.Combo("##button", GetName(shortcut.Button));
        if (!combo) return false;

        using var color = ImRaii.PushColor(ImGuiCol.Text, ImGuiColors.DalamudWhite);
        var tryOn = shortcut.Action == ShortcutAction.TryOn;
        var changed = false;
        foreach (var button in MouseButtons) {
            if (!tryOn && button != VirtualKey.RBUTTON) continue;
            if (!ImGui.Selectable(GetName(button), shortcut.Button == button)) continue;
            shortcut.Button = button;
            changed = true;
        }

        if (tryOn && ImGui.Selectable("Keyboard key...", !Keys.IsMouseButton(shortcut.Button))) StartKeyCapture(shortcut, false);
        return changed;
    }

    private void StartKeyCapture(Shortcut shortcut, bool modifier) {
        capturing = shortcut;
        capturingModifier = modifier;
        keysHeldBeforeCapture.Clear();
        keysHeldBeforeCapture.UnionWith(BindableKeys.Where(Keys.IsDown));
    }

    private bool UpdateKeyCapture() {
        if (capturing == null) return false;

        if (Keys.IsDown(VirtualKey.ESCAPE)) {
            capturing = null;
            return false;
        }

        keysHeldBeforeCapture.RemoveWhere(key => !Keys.IsDown(key));
        foreach (var key in BindableKeys) {
            if (!Keys.IsDown(key) || keysHeldBeforeCapture.Contains(key)) continue;

            if (capturingModifier) capturing.HeldKey = key;
            else capturing.Button = key;
            capturing = null;
            return true;
        }

        return false;
    }

    private Shortcut CreateShortcut() {
        foreach (var modifiers in ModifierChoices) {
            foreach (var button in MouseButtons) {
                var shortcut = new Shortcut { Modifiers = modifiers, Button = button };
                if (!config.IsConflicting(shortcut)) return shortcut;
            }
        }

        return new Shortcut();
    }

    private static bool IsBindable(VirtualKey key) =>
        (int)key is > 0 and < FirstUnsupportedKey and not (>= 21 and <= 31)
        && !Keys.IsMouseButton(key)
        && key is not (VirtualKey.CONTROL or VirtualKey.SHIFT or VirtualKey.MENU or VirtualKey.LCONTROL or VirtualKey.RCONTROL
            or VirtualKey.LSHIFT or VirtualKey.RSHIFT or VirtualKey.LMENU or VirtualKey.RMENU or VirtualKey.LWIN or VirtualKey.RWIN or VirtualKey.ESCAPE);

    private static string GetName(ShortcutAction action) => action switch {
        ShortcutAction.TryOn => "Try On",
        ShortcutAction.Store => "Store / Retrieve",
        _ => action.ToString(),
    };

    private static string GetName(ModifierKeys modifiers) =>
        string.Join(" + ", new[] { ModifierKeys.Ctrl, ModifierKeys.Shift, ModifierKeys.Alt }.Where(m => modifiers.HasFlag(m)));

    private static string GetName(VirtualKey button) => button switch {
        VirtualKey.LBUTTON => "Left Click",
        VirtualKey.RBUTTON => "Right Click",
        VirtualKey.MBUTTON => "Middle Click",
        VirtualKey.XBUTTON1 => "Mouse 4",
        VirtualKey.XBUTTON2 => "Mouse 5",
        _ => button.GetFancyName(),
    };
}
