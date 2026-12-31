using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;

namespace MouseShortcuts.Windows;

internal sealed class ConfigWindow : Window {
    private readonly IDalamudPluginInterface pluginInterface;
    private readonly Configuration config;

    public ConfigWindow(IDalamudPluginInterface pluginInterface, Configuration config) : base("Mouse Shortcuts", ImGuiWindowFlags.AlwaysAutoResize) {
        this.pluginInterface = pluginInterface;
        this.config = config;
    }

    public override void Draw() {
        var changed = ImGui.Checkbox("Ctrl + Left Click to try on", ref config.TryOn);
        ImGui.TextDisabled("Also removes items inside the Try On window.");
        ImGui.Spacing();

        changed |= ImGui.Checkbox("Ctrl + Right Click to sell", ref config.QuickSell);
        ImGui.TextDisabled("Sells immediately at a vendor or through a retainer.");

        ImGui.Spacing();

        changed |= ImGui.Checkbox("Shift + Right Click to split", ref config.Split);
        ImGui.TextDisabled("Opens the game's Split window for a stack.");

        if (changed) pluginInterface.SavePluginConfig(config);
    }
}
