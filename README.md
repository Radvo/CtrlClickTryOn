# Mouse Shortcuts

Mouse shortcuts for items. Open the settings with `/mouseshortcuts` or `/ms`, press **+**, and choose a function, a modifier and a button or key. Then hover an item and press the shortcut, such as **Ctrl + Left Click** or **Ctrl + A**.

Current supported functions are Try On, Sell, Split, Store / Retrieve (Retainer, Saddlebag), Discard and Use.

By default, **Ctrl + Left Click** tries on and **Shift + Right Click** splits. Everything else is off until you add it.

### Shortcuts

- Every shortcut needs a modifier: Ctrl, Shift, Alt or a combination of them. You can also use another key as the modifier.
- Two shortcuts with the same input show a conflict and stay off until you change one.
- Punctuation keys, Num Lock, Scroll Lock, F17 to F24 and Japanese input keys can't be bound.
- Chat item links can only be tried on with a left click.

### How it works

- Try On also removes items inside the Try On window.
- Sell, Split, Store / Retrieve, Discard and Use only pick entries from the game's own item menu. If an entry isn't there or is greyed out, nothing is picked and the menu stays open.
- When one of these is on a key, or a button other than right click, the game receives your press over an item as a right click, so that its menu opens.

### Take care

- Sales usually happen without a confirmation. Any prompt the game does show is left for you to answer.
- Equipped items are never sold or discarded.
- Use can consume an item straight away.
- If another plugin answers confirmation boxes for you, it will answer the discard one too.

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
