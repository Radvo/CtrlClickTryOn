using Dalamud.Configuration;

namespace MouseShortcuts;

public class Configuration : IPluginConfiguration {
    public int Version { get; set; } = 1;

    public bool TryOn = true;
    public bool QuickSell;
    public bool Split = true;
}
