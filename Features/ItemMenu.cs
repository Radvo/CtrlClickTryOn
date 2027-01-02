using System;
using System.Linq;
using Dalamud.Game.ClientState.Keys;
using Dalamud.Hooking;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.System.Input;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lumina.Excel.Sheets;

namespace MouseShortcuts.Features;

internal sealed unsafe class ItemMenu : IDisposable {

    private readonly Configuration config;
    private readonly InputHandler input;
    private readonly string[] splitTexts;
    private readonly string[] vendorSellTexts;
    private readonly string[] retainerSellTexts;
    private readonly string[] storeTexts;
    private readonly string[] discardTexts;
    private readonly string[] useTexts;
    private readonly Hook<AgentInventoryContext.Delegates.OpenForItemSlot> openForItemSlotHook;

    public ItemMenu(Configuration config, InputHandler input) {
        this.config = config;
        this.input = input;

        splitTexts = GetTexts(92);
        vendorSellTexts = GetTexts(93);
        retainerSellTexts = GetTexts(5480);
        storeTexts = GetTexts(97, 98, 881, 887);
        discardTexts = GetTexts(91);
        useTexts = GetTexts(90);

        openForItemSlotHook = Service.Interop.HookFromAddress<AgentInventoryContext.Delegates.OpenForItemSlot>(AgentInventoryContext.Addresses.OpenForItemSlot.Value, OpenForItemSlotDetour);
        openForItemSlotHook.Enable();
    }

    public void Dispose() => openForItemSlotHook.Dispose();

    private void OpenForItemSlotDetour(AgentInventoryContext* agent, InventoryType inventoryType, int slot, int a4, uint addonId) {
        openForItemSlotHook.Original(agent, inventoryType, slot, a4, addonId);

        try {
            var action = input.SwappedAction ?? (IsRightClick() ? config.FindHeldShortcut(VirtualKey.RBUTTON)?.Action : null);
            switch (action) {
                case ShortcutAction.Sell when inventoryType is not (InventoryType.EquippedItems or InventoryType.RetainerEquippedItems):
                    if (TrySelect(agent, IsShopOpen() ? vendorSellTexts : retainerSellTexts)) agent->AgentInterface.Hide();
                    break;
                case ShortcutAction.Split:
                    TrySelect(agent, splitTexts);
                    break;
                case ShortcutAction.Store:
                    TrySelect(agent, storeTexts);
                    break;
                case ShortcutAction.Discard when inventoryType is not (InventoryType.EquippedItems or InventoryType.RetainerEquippedItems):
                    TrySelect(agent, discardTexts);
                    break;
                case ShortcutAction.Use:
                    TrySelect(agent, useTexts);
                    break;
            }
        } catch (Exception ex) {
            Service.Log.Error(ex, "Error in OpenForItemSlotDetour");
        }
    }

    private static bool IsShopOpen() {
        var shop = AtkStage.Instance()->RaptureAtkUnitManager->GetAddonByName("Shop");
        return shop != null && shop->IsVisible;
    }

    private static string[] GetTexts(params uint[] rowIds) {
        var sheet = Service.Data.GetExcelSheet<Addon>();
        return rowIds.Select(rowId => sheet.GetRow(rowId).Text.ExtractText()).ToArray();
    }

    private static bool IsRightClick() {
        var inputData = UIInputData.Instance();
        if (inputData == null) return false;

        var buttons = inputData->CursorInputs.MouseButtonPressedFlags | inputData->CursorInputs.MouseButtonReleasedFlags;
        return buttons.HasFlag(MouseButtonFlags.RBUTTON);
    }

    private static bool TrySelect(AgentInventoryContext* agent, ReadOnlySpan<string> labels) {
        var menuId = agent->AgentInterface.GetAddonId();
        if (menuId is 0 or > ushort.MaxValue) return false;

        var menu = AtkStage.Instance()->RaptureAtkUnitManager->GetAddonById((ushort)menuId);
        if (menu == null || menu->NameString != "ContextMenu") return false;

        for (var i = 0; i < agent->ContextItemCount; i++) {
            var label = GetString(agent->EventParams[agent->ContexItemStartIndex + i]);
            if (label == null || !labels.Contains(label)) continue;
            if (IsDisabled(agent, i)) return false;

            Service.Log.Debug($"{label}: {agent->TargetInventoryId} slot {agent->TargetInventorySlotId}");
            SelectMenuEntry(menu, i);
            menu->Close(false);
            return true;
        }

        return false;
    }

    private static bool IsDisabled(AgentInventoryContext* agent, int index) =>
        agent->IsContextItemDisabled(index) || agent->IsContextItemDisabled(agent->ContexItemStartIndex + index);

    private static string? GetString(AtkValue value) {
        if (value.Type is not (AtkValueType.String or AtkValueType.ManagedString)) return null;
        return value.String.ToString();
    }

    private static void SelectMenuEntry(AtkUnitBase* menu, int index) {
        var values = stackalloc AtkValue[5];
        values[0] = new AtkValue { Type = AtkValueType.Int, Int = 0 };
        values[1] = new AtkValue { Type = AtkValueType.Int, Int = index };
        values[2] = new AtkValue { Type = AtkValueType.UInt, UInt = 0 };
        values[3] = new AtkValue { Type = AtkValueType.Int, Int = 0 };
        values[4] = new AtkValue { Type = AtkValueType.Int, Int = 0 };
        menu->FireCallback(5, values);
    }
}
