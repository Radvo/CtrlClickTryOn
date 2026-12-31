using System;
using System.Collections.Generic;
using Dalamud.Game.ClientState.Keys;
using Dalamud.Hooking;
using FFXIVClientStructs.FFXIV.Client.System.Input;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace MouseShortcuts.Features;

internal sealed unsafe class InputHandler : IDisposable {
    private static readonly (VirtualKey Key, MouseButtonFlags Button)[] MouseButtons = [
        (VirtualKey.LBUTTON, MouseButtonFlags.LBUTTON),
        (VirtualKey.RBUTTON, MouseButtonFlags.RBUTTON),
        (VirtualKey.MBUTTON, MouseButtonFlags.MBUTTON),
        (VirtualKey.XBUTTON1, MouseButtonFlags.XBUTTON1),
        (VirtualKey.XBUTTON2, MouseButtonFlags.XBUTTON2),
    ];

    private readonly Hook<AtkModule.Delegates.HandleInput> handleInputHook;

    private readonly Configuration config;
    private readonly TryOn tryOn;

    private readonly HashSet<VirtualKey> pressedKeys = [];
    private readonly HashSet<VirtualKey> consumedKeys = [];
    private MouseButtonFlags blockedButtons;
    private MouseButtonFlags swappedButton;
    private bool swapReleased;

    public ShortcutAction? SwappedAction { get; private set; }

    public InputHandler(Configuration config, TryOn tryOn) {
        this.config = config;
        this.tryOn = tryOn;

        handleInputHook = Service.Interop.HookFromAddress<AtkModule.Delegates.HandleInput>(AtkModule.Addresses.HandleInput.Value, HandleInputDetour);
        handleInputHook.Enable();
    }

    public void Dispose() => handleInputHook.Dispose();

    private byte HandleInputDetour(AtkModule* atkModule, UIInputData* inputData, bool isPadMouseModeEnabled) {
        var blocked = MouseButtonFlags.None;
        var swapped = MouseButtonFlags.None;
        try {
            if (inputData != null) {
                ConsumeKeys(atkModule, inputData);
                UpdateMouseButtons(inputData->CursorInputs);
                blocked = blockedButtons;
                swapped = swappedButton;
                ForgetReleasedButtons(inputData->CursorInputs.MouseButtonHeldFlags);
            }
        } catch (Exception ex) {
            blockedButtons = swappedButton = blocked = swapped = MouseButtonFlags.None;
            SwappedAction = null;
            Service.Log.Error(ex, "Error in HandleInputDetour");
        }

        if (blocked == MouseButtonFlags.None && swapped == MouseButtonFlags.None) {
            return handleInputHook.Original(atkModule, inputData, isPadMouseModeEnabled);
        }

        var original = inputData->CursorInputs;
        var originalFiltered = inputData->UIFilteredCursorInputs;
        ClearButtons(ref inputData->CursorInputs, blocked);
        ClearButtons(ref inputData->UIFilteredCursorInputs, blocked);
        if (swapped != MouseButtonFlags.None) {
            SwapToRightButton(ref inputData->CursorInputs, original, swapped);
            SwapToRightButton(ref inputData->UIFilteredCursorInputs, swapped == MouseButtonFlags.LBUTTON ? originalFiltered : original, swapped);
        }

        var retVal = handleInputHook.Original(atkModule, inputData, isPadMouseModeEnabled);

        inputData->CursorInputs.MouseButtonHeldFlags = original.MouseButtonHeldFlags;
        inputData->CursorInputs.MouseButtonPressedFlags = original.MouseButtonPressedFlags;
        inputData->CursorInputs.MouseButtonReleasedFlags = original.MouseButtonReleasedFlags;
        inputData->CursorInputs.MouseButtonHeldThrottledFlags = original.MouseButtonHeldThrottledFlags;
        return retVal;
    }

    private void UpdateMouseButtons(CursorInputData cursor) {
        var pressed = cursor.MouseButtonPressedFlags;
        if (swapReleased || pressed.HasFlag(MouseButtonFlags.RBUTTON)) {
            swappedButton = MouseButtonFlags.None;
            swapReleased = false;
            SwappedAction = null;
        }

        foreach (var (key, button) in MouseButtons) {
            if (!pressed.HasFlag(button)) continue;

            blockedButtons &= ~button;
            if (swappedButton == button) {
                swappedButton = MouseButtonFlags.None;
                SwappedAction = null;
            }

            var action = config.FindHeldShortcut(key)?.Action;
            if (action == ShortcutAction.TryOn) {
                if (tryOn.TryHandleItemClick()) blockedButtons |= button;
            } else if (action != null && button != MouseButtonFlags.RBUTTON && !cursor.MouseButtonHeldFlags.HasFlag(MouseButtonFlags.RBUTTON) && IsOverMenuItem()) {
                swappedButton = button;
                SwappedAction = action;
            }
        }
    }

    private void ForgetReleasedButtons(MouseButtonFlags held) {
        blockedButtons &= held;
        if (swappedButton == MouseButtonFlags.None || held.HasFlag(swappedButton)) return;

        swappedButton = MouseButtonFlags.None;
        swapReleased = true;
    }

    private void ConsumeKeys(AtkModule* atkModule, UIInputData* inputData) {
        foreach (var shortcut in config.Shortcuts!) {
            var key = shortcut.Button;
            if (Keys.IsMouseButton(key)) continue;

            if (!Keys.IsDown(key)) {
                pressedKeys.Remove(key);
                consumedKeys.Remove(key);
                continue;
            }

            if (pressedKeys.Add(key) && !atkModule->IsTextInputActive()
                && config.FindHeldShortcut(key)?.Action == ShortcutAction.TryOn && tryOn.TryHandleItemClick()) consumedKeys.Add(key);
            if (consumedKeys.Contains(key)) inputData->KeyboardInputs.KeyState[(int)key] = default;
        }
    }

    private static bool IsOverMenuItem() =>
        ItemUnderCursor.TryGet(out _, out var addonName) && addonName != "Tryon" && !addonName.StartsWith("ChatLog", StringComparison.Ordinal);

    private static void ClearButtons(ref CursorInputData cursor, MouseButtonFlags buttons) {
        cursor.MouseButtonHeldFlags &= ~buttons;
        cursor.MouseButtonPressedFlags &= ~buttons;
        cursor.MouseButtonReleasedFlags &= ~buttons;
        cursor.MouseButtonHeldThrottledFlags &= ~buttons;
    }

    private static void SwapToRightButton(ref CursorInputData cursor, CursorInputData source, MouseButtonFlags button) {
        cursor.MouseButtonHeldFlags = Swap(cursor.MouseButtonHeldFlags, source.MouseButtonHeldFlags, button);
        cursor.MouseButtonPressedFlags = Swap(cursor.MouseButtonPressedFlags, source.MouseButtonPressedFlags, button);
        cursor.MouseButtonReleasedFlags = Swap(cursor.MouseButtonReleasedFlags, source.MouseButtonReleasedFlags, button);
        cursor.MouseButtonHeldThrottledFlags = Swap(cursor.MouseButtonHeldThrottledFlags, source.MouseButtonHeldThrottledFlags, button);
    }

    private static MouseButtonFlags Swap(MouseButtonFlags target, MouseButtonFlags source, MouseButtonFlags button) =>
        (target & ~button) | (source.HasFlag(button) ? MouseButtonFlags.RBUTTON : MouseButtonFlags.None);
}
