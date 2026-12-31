using Dalamud.Utility;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace MouseShortcuts;

internal static unsafe class ItemUnderCursor {
    public static bool TryGet(out uint itemId, out string addonName) {
        itemId = 0;
        addonName = string.Empty;

        var hoveredId = Service.GameGui.HoveredItem;
        if (hoveredId is 0 or > uint.MaxValue) return false;

        var agent = AgentItemDetail.Instance();
        if (agent == null || !agent->IsAgentActive()) return false;

        var stage = AtkStage.Instance();
        if (stage == null || stage->AtkCollisionManager == null) return false;

        var addon = stage->AtkCollisionManager->IntersectingAddon;
        if (addon == null) return false;

        itemId = ItemUtil.GetBaseId((uint)hoveredId).ItemId;
        addonName = addon->NameString;
        return true;
    }
}
