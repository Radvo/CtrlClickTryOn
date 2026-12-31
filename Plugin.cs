using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using MouseShortcuts.Features;
using MouseShortcuts.Windows;

namespace MouseShortcuts;

public sealed class Plugin : IDalamudPlugin {
    private static readonly string[] CommandNames = ["/mouseshortcuts", "/ms"];

    private readonly IDalamudPluginInterface pluginInterface;
    private readonly WindowSystem windowSystem = new("MouseShortcuts");
    private readonly ConfigWindow configWindow;
    private readonly TryOn? tryOn;
    private readonly InputHandler? inputHandler;
    private readonly ItemMenu? itemMenu;

    public Plugin(IDalamudPluginInterface pluginInterface) {
        this.pluginInterface = pluginInterface;
        pluginInterface.Create<Service>();

        var config = pluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        config.AddDefaultShortcuts();
        configWindow = new ConfigWindow(pluginInterface, config);
        windowSystem.AddWindow(configWindow);

        foreach (var name in CommandNames) {
            Service.Commands.AddHandler(name, new CommandInfo(OnCommand) { HelpMessage = "Open the Mouse Shortcuts settings." });
        }

        try {
            tryOn = new TryOn(config);
            inputHandler = new InputHandler(config, tryOn);
            itemMenu = new ItemMenu(config, inputHandler);
        } catch {
            Dispose();
            throw;
        }

        pluginInterface.UiBuilder.Draw += windowSystem.Draw;
        pluginInterface.UiBuilder.OpenConfigUi += configWindow.Toggle;
        pluginInterface.UiBuilder.OpenMainUi += configWindow.Toggle;
    }

    public void Dispose() {
        foreach (var name in CommandNames) Service.Commands.RemoveHandler(name);

        pluginInterface.UiBuilder.Draw -= windowSystem.Draw;
        pluginInterface.UiBuilder.OpenConfigUi -= configWindow.Toggle;
        pluginInterface.UiBuilder.OpenMainUi -= configWindow.Toggle;
        windowSystem.RemoveAllWindows();

        itemMenu?.Dispose();
        inputHandler?.Dispose();
        tryOn?.Dispose();
    }

    private void OnCommand(string command, string arguments) => configWindow.Toggle();
}
