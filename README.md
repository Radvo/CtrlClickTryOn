# Ctrl+Click Try On

Hold **Ctrl** and **left-click** a piece of equipment, or an item link in chat, to open it in the Try On window.

- Ctrl+Click an item inside the Try On window to remove it.
- Your own gear is shown with its dyes, glamour and company crest.
- Other clicks behave normally, including Ctrl+Click on anything that isn't equipment.
- Ctrl+Shift+Click and Ctrl+Alt+Click are left alone.

## Install

1. In game, type `/xlsettings` and open the **Experimental** tab.
2. Under **Custom Plugin Repositories**, add the address below and save.

```
https://raw.githubusercontent.com/Radvo/CtrlClickTryOn/main/repo.json
```

3. Type `/xlplugins`, search for **Ctrl+Click Try On** and install it.

## Build

```powershell
dotnet build -c Release
```

Needs the .NET 10 SDK, and Dalamud installed through XIVLauncher.
