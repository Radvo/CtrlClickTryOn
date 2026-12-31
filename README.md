# Mouse Shortcuts

Mouse shortcuts for items. Turn each one on or off in the settings, opened with `/mouseshortcuts` or `/ms`.

## Try On (on by default)

- **Ctrl + Left Click** a piece of equipment, or an item link in chat, to try it on.
- **Ctrl + Left Click** an item inside the Try On window to remove it.

## Sell (off by default)

- **Ctrl + Right Click** an item to pick **Sell** or **Have Retainer Sell Items** from its menu.
- Nothing happens if the menu has neither option, or if the option is greyed out.
- The sale is immediate. Confirmation prompts from the game still appear and are left for you to answer.
- Equipped items are never sold.

## Split (on by default)

- **Shift + Right Click** a stack to open the game's **Split** window.

## Install

1. In game, type `/xlsettings` and open the **Experimental** tab.
2. Under **Custom Plugin Repositories**, add the address below and save.

```
https://raw.githubusercontent.com/Radvo/MouseShortcuts/main/repo.json
```

3. Type `/xlplugins`, search for **Mouse Shortcuts** and install it.

## Build

```powershell
dotnet build -c Release
```

Needs the .NET 10 SDK, and Dalamud installed through XIVLauncher.
