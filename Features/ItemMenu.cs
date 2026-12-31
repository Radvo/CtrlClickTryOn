using System;
using Dalamud.Hooking;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.System.Input;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lumina.Excel.Sheets;

namespace MouseShortcuts.Features;

internal sealed unsafe class ItemMenu : IDisposable {
    private const uint SplitTextId = 92;
    private const uint SellTextId = 93;
    private const uint RetainerSellTextId = 5480;

    private readonly Configuration config;
    private readonly string splitText;
    private readonly string sellText;
    private readonly string retainerSellText;
    private readonly Hook<AgentInventoryContext.Delegates.OpenForItemSlot> openForItemSlotHook;

    public ItemMenu(Configuration config) {
        this.config = config;

        var addonSheet = Service.Data.GetExcelSheet<Addon>();
        splitText = addonSheet.GetRow(SplitTextId).Text.ExtractText();
        sellText = addonSheet.GetRow(SellTextId).Text.ExtractText();
        retainerSellText = addonSheet.GetRow(RetainerSellTextId).Text.ExtractText();

        openForItemSlotHook = Service.Interop.HookFromAddress<AgentInventoryContext.Delegates.OpenForItemSlot>(AgentInventoryContext.Addresses.OpenForItemSlot.Value, OpenForItemSlotDetour);
        openForItemSlotHook.Enable();
    }

    public void Dispose() => openForItemSlotHook.Dispose();

    private void OpenForItemSlotDetour(AgentInventoryContext* agent, InventoryType inventoryType, int slot, int a4, uint addonId) {
        openForItemSlotHook.Original(agent, inventoryType, slot, a4, addonId);

        try {
            if (!IsRightClick()) return;

            if (config.QuickSell && Modifiers.IsOnlyCtrlHeld) {
                if (inventoryType is InventoryType.EquippedItems or InventoryType.RetainerEquippedItems) return;
                if (TrySelect(agent, sellText, retainerSellText)) agent->AgentInterface.Hide();
            } else if (config.Split && Modifiers.IsOnlyShiftHeld) {
                TrySelect(agent, splitText);
            }
        } catch (Exception ex) {
            Service.Log.Error(ex, "Error in OpenForItemSlotDetour");
        }
    }

    private static bool IsRightClick() {
        var inputData = UIInputData.Instance();
        if (inputData == null) return false;

        var buttons = inputData->CursorInputs.MouseButtonPressedFlags | inputData->CursorInputs.MouseButtonReleasedFlags;
        return buttons.HasFlag(MouseButtonFlags.RBUTTON);
    }

    private static bool TrySelect(AgentInventoryContext* agent, params ReadOnlySpan<string> labels) {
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
