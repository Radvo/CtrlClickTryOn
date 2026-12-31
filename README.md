# Mouse Shortcuts

Mouse shortcuts for items. Open the settings with `/mouseshortcuts` or `/ms`, press **+**, and choose a function, a modifier and a button.

| Function | Button | What it does |
|---|---|---|
| Try On | Any mouse button or a keyboard key | Tries on the item under the cursor, or removes it inside the Try On window |
| Sell | Right click | Picks **Sell** or **Have Retainer Sell Items** |
| Split | Right click | Opens the **Split** window |
| Store / Retrieve | Right click | Moves a stack to or from a retainer or the saddlebag |
| Discard | Right click | Picks **Discard**, leaving the game's confirmation for you to answer |

- A modifier is required: Ctrl, Shift, Alt, a combination of them, or a custom key you hold.
- Shortcuts with the same input are shown in red and stay off until changed.
- Chat item links can only be tried on with a left click.
- Punctuation keys, Num Lock, Scroll Lock, F17 to F24 and Japanese input keys can't be bound.
- Right click shortcuts only pick entries the game's menu already offers. Sales usually happen without a prompt. Any confirmation the game does show is left for you to answer, and equipped items are never sold or discarded.
- Plugins that answer confirmation boxes for you will also answer the discard one.
- Defaults are **Ctrl + Left Click** to try on and **Shift + Right Click** to split.

## Install

1. In game, type `/xlsettings` and open the **Experimental** tab.
2. Under **Custom Plugin Repositories**, add the address below and save.

```
https://raw.githubusercontent.com/Radvo/RadvoQoL/main/repo.json
```

3. Type `/xlplugins`, search for **Mouse Shortcuts** and install it.

## Build

```powershell
dotnet build -c Release
```

Needs the .NET 10 SDK, and Dalamud installed through XIVLauncher.

## Credits and licence

The selling shortcut was inspired by **Quick Sell Items at Vendors** from [SimpleTweaks](https://github.com/Caraxi/SimpleTweaksPlugin) by Caraxi, and works in a closely similar way.

Licensed under the [GNU Affero General Public License v3.0](LICENSE).
