using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Dalamud.Game.ClientState.Keys;
using Dalamud.Hooking;
using Dalamud.Utility;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.System.Input;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lumina.Excel.Sheets;
using Lumina.Text.Payloads;
using Action = System.Action;

namespace MouseShortcuts.Features;

internal sealed unsafe class TryOn : IDisposable {
    private const ulong RemoveEventKind = 3;

    private static readonly (VirtualKey Key, MouseButtonFlags Button)[] MouseButtons = [
        (VirtualKey.LBUTTON, MouseButtonFlags.LBUTTON),
        (VirtualKey.RBUTTON, MouseButtonFlags.RBUTTON),
        (VirtualKey.MBUTTON, MouseButtonFlags.MBUTTON),
        (VirtualKey.XBUTTON1, MouseButtonFlags.XBUTTON1),
        (VirtualKey.XBUTTON2, MouseButtonFlags.XBUTTON2),
    ];

    private readonly record struct TryOnRequest(uint ItemId, uint GlamourId = 0, byte Stain0 = 0, byte Stain1 = 0, bool HasCrest = false);

    private readonly Hook<AtkModule.Delegates.HandleInput>? handleInputHook;
    private readonly Hook<AgentItemDetail.Delegates.OnItemHovered>? itemHoveredHook;
    private readonly Hook<LogViewer.Delegates.HandleLinkClick>? linkClickHook;

    private readonly Configuration config;

    private TryOnRequest hoveredItem;
    private readonly HashSet<VirtualKey> pressedKeys = [];
    private readonly HashSet<VirtualKey> consumedKeys = [];
    private MouseButtonFlags blockedButtons;

    public TryOn(Configuration config) {
        this.config = config;

        try {
            handleInputHook = Service.Interop.HookFromAddress<AtkModule.Delegates.HandleInput>(AtkModule.Addresses.HandleInput.Value, HandleInputDetour);
            itemHoveredHook = Service.Interop.HookFromAddress<AgentItemDetail.Delegates.OnItemHovered>(AgentItemDetail.Addresses.OnItemHovered.Value, ItemHoveredDetour);
            linkClickHook = Service.Interop.HookFromAddress<LogViewer.Delegates.HandleLinkClick>(LogViewer.Addresses.HandleLinkClick.Value, LinkClickDetour);

            itemHoveredHook.Enable();
            linkClickHook.Enable();
            handleInputHook.Enable();
        } catch {
            Dispose();
            throw;
        }
    }

    public void Dispose() {
        handleInputHook?.Dispose();
        linkClickHook?.Dispose();
        itemHoveredHook?.Dispose();
    }

    private byte HandleInputDetour(AtkModule* atkModule, UIInputData* inputData, bool isPadMouseModeEnabled) {
        var buttons = MouseButtonFlags.None;
        try {
            if (inputData != null) {
                ConsumeKeys(atkModule, inputData);
                buttons = UpdateBlockedButtons(inputData);
            }
        } catch (Exception ex) {
            blockedButtons = MouseButtonFlags.None;
            Service.Log.Error(ex, "Error in HandleInputDetour");
        }

        if (buttons == MouseButtonFlags.None) return handleInputHook!.Original(atkModule, inputData, isPadMouseModeEnabled);

        var original = inputData->CursorInputs;
        ClearButtons(ref inputData->CursorInputs, buttons);
        ClearButtons(ref inputData->UIFilteredCursorInputs, buttons);

        var retVal = handleInputHook!.Original(atkModule, inputData, isPadMouseModeEnabled);

        inputData->CursorInputs.MouseButtonHeldFlags = original.MouseButtonHeldFlags;
        inputData->CursorInputs.MouseButtonPressedFlags = original.MouseButtonPressedFlags;
        inputData->CursorInputs.MouseButtonReleasedFlags = original.MouseButtonReleasedFlags;
        inputData->CursorInputs.MouseButtonHeldThrottledFlags = original.MouseButtonHeldThrottledFlags;
        return retVal;
    }

    private MouseButtonFlags UpdateBlockedButtons(UIInputData* inputData) {
        foreach (var (key, button) in MouseButtons) {
            if (!inputData->CursorInputs.MouseButtonPressedFlags.HasFlag(button)) continue;

            blockedButtons &= ~button;
            if (IsTryOnShortcutHeld(key) && TryHandleItemClick()) blockedButtons |= button;
        }

        var buttons = blockedButtons;
        blockedButtons &= inputData->CursorInputs.MouseButtonHeldFlags;
        return buttons;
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

            if (pressedKeys.Add(key) && !atkModule->IsTextInputActive() && IsTryOnShortcutHeld(key) && TryHandleItemClick()) consumedKeys.Add(key);
            if (consumedKeys.Contains(key)) inputData->KeyboardInputs.KeyState[(int)key] = default;
        }
    }

    private bool IsTryOnShortcutHeld(VirtualKey button) => config.FindHeldShortcut(button)?.Action == ShortcutAction.TryOn;

    private bool TryHandleItemClick() {
        var hoveredId = Service.GameGui.HoveredItem;
        if (hoveredId is 0 or > uint.MaxValue) return false;

        var agent = AgentItemDetail.Instance();
        if (agent == null || !agent->IsAgentActive()) return false;

        var stage = AtkStage.Instance();
        if (stage == null || stage->AtkCollisionManager == null) return false;

        var addon = stage->AtkCollisionManager->IntersectingAddon;
        if (addon == null) return false;

        var addonName = addon->NameString;
        var itemId = ItemUtil.GetBaseId((uint)hoveredId).ItemId;

        if (addonName.StartsWith("ChatLog", StringComparison.Ordinal)) return false;
        if (addonName == "Tryon") return TryRemove(itemId);
        return TryTryOn(hoveredItem.ItemId == itemId ? hoveredItem : new TryOnRequest(itemId));
    }

    private bool ItemHoveredDetour(AgentItemDetail* agent, InventoryItem** outItem, InventoryType* container, short* slot, uint itemId, uint rowIdOrIndex, InventoryItem* item) {
        var retVal = itemHoveredHook!.Original(agent, outItem, container, slot, itemId, rowIdOrIndex, item);
        try {
            hoveredItem = default;
            if (item == null || item->IsSymbolic || item->ItemId == 0) return retVal;
            hoveredItem = new TryOnRequest(
                ItemUtil.GetBaseId(item->ItemId).ItemId,
                item->GlamourId,
                item->Stains[0],
                item->Stains[1],
                item->Flags.HasFlag(InventoryItem.ItemFlags.CompanyCrestApplied));
        } catch (Exception ex) {
            Service.Log.Error(ex, "Error in ItemHoveredDetour");
        }

        return retVal;
    }

    private void LinkClickDetour(LogViewer* logViewer, LinkData* linkData) {
        try {
            if (linkData != null && linkData->LinkType == (byte)LinkMacroPayloadType.Item && IsTryOnShortcutHeld(VirtualKey.LBUTTON)) {
                if (TryTryOn(new TryOnRequest(ItemUtil.GetBaseId(linkData->UIntValue1).ItemId))) return;
            }
        } catch (Exception ex) {
            Service.Log.Error(ex, "Error in LinkClickDetour");
        }

        linkClickHook!.Original(logViewer, linkData);
    }

    private static bool TryTryOn(TryOnRequest request) {
        if (!HasAppearance(request.ItemId)) return false;

        RunNextTick(() => {
            Service.Log.Debug($"Try on {request}");
            AgentTryon.TryOn(0, request.ItemId, request.Stain0, request.Stain1, request.GlamourId, request.HasCrest);
        });
        return true;
    }

    private static bool TryRemove(uint itemId) {
        if (FindTryOnItem(itemId) == null) return false;

        RunNextTick(() => {
            var item = FindTryOnItem(itemId);
            if (item == null) return;

            Service.Log.Debug($"Remove {itemId} from try on");
            var agent = AgentTryon.Instance();
            var returnValue = new AtkValue();
            var value = new AtkValue { Type = AtkValueType.Int, Int = 0 };
            agent->ContextMenuItem = item;
            agent->ReceiveEvent(&returnValue, &value, 1, RemoveEventKind);
        });
        return true;
    }

    private static AgentTryon.TryOnItem* FindTryOnItem(uint itemId) {
        var agent = AgentTryon.Instance();
        if (agent == null) return null;

        for (var i = 0; i < agent->TryOnItems.Length; i++) {
            var item = (AgentTryon.TryOnItem*)Unsafe.AsPointer(ref agent->TryOnItems[i]);
            if (item->Id == 0) continue;
            if (ItemUtil.GetBaseId(item->Id).ItemId == itemId || ItemUtil.GetBaseId(item->GlamourId).ItemId == itemId) return item;
        }

        return null;
    }

    private static void RunNextTick(Action action) {
        Service.Framework.RunOnTick(() => {
            try {
                action();
            } catch (Exception ex) {
                Service.Log.Error(ex, "Error updating the try on window");
            }
        }, delayTicks: 1);
    }

    private static bool HasAppearance(uint itemId) {
        if (!Service.Data.GetExcelSheet<Item>().TryGetRow(itemId, out var item)) return false;
        return item.EquipSlotCategory is { RowId: not 0, ValueNullable: { Waist: 0, SoulCrystal: 0 } };
    }

    private static void ClearButtons(ref CursorInputData cursor, MouseButtonFlags buttons) {
        cursor.MouseButtonHeldFlags &= ~buttons;
        cursor.MouseButtonPressedFlags &= ~buttons;
        cursor.MouseButtonReleasedFlags &= ~buttons;
        cursor.MouseButtonHeldThrottledFlags &= ~buttons;
    }
}
