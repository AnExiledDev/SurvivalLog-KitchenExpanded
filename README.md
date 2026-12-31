# Kitchen Expanded

Adds the Professional Stove to Survival Log, a big electric stove from a restaurant kitchen. It holds 10 ingredients, cooks faster than any other stove, and makes two different dishes at once from the first day. Turn on its fuel backup and it keeps cooking on fuel when the power is out.

It goes where a Large Stove goes. It has its own model and icon. You can craft it in any of the game's 8 colors, or dye it later like other furniture. The color goes on the painted panels, and the steel stays steel.

## What it does

These are the default settings, and you can change every number for the Professional Stove.

| Stove | Runs on | Ingredients | Cooking speed | Quality bonus | Power use | Fuel use |
| --- | --- | --- | --- | --- | --- | --- |
| Fueled Stove | Fuel | 4 | 1 | 0 | none | 0.45 |
| Large Stove | Fuel | 5 | 1.2 | 5 | none | 0.45 |
| Professional Stove | Electricity, with fuel as a backup | 10 | 1.5 | 5 | 40 | 0.45, only on backup |

- **Electric**: with the power on, the stove cooks on electricity and burns no fuel. It draws 40 power while it cooks, like the Electric Oven, and shows in the power panel. It needs no fuel to start.
- **Fuel backup**: a switch on the stove's cooking screen, off until you turn it on. Each stove has its own, and your save keeps it. With it on, the stove burns the fuel in its slots when the power is out, and goes back to electricity when the power comes back. The food keeps cooking through the switch.
- **No power**: with the backup off, the stove won't start, and a cook that is already going pauses, like the game's other electric cookers. With the backup on but no fuel, it won't start, or pauses until you add fuel or the power comes back. The screen says which one it is using and why it stopped.
- The fuel slots are always on the screen, so you can load the backup before an outage. Fuel the stove isn't burning can be taken out at any time.

- **Several dishes at once**: the game only lets you make several dishes in one pot from Cooking level 3. The Professional Stove makes up to 2 before that. From level 3 it makes as many as its ingredients allow, like any other stove.
- **They cook at the same time**: a pot with several dishes takes as long as the slowest dish. On the game's stoves, the time of every dish is added up.
- Large foods can fill the pot before you reach 10.

## What you see while it cooks

- The burners light, the pots steam, the lids rattle, and the hood fan spins. The ovens and the hood light up too.
- One dish uses the left side of the stove. With two or more, the right side lights up as well and the fan spins faster.
- The timer on the stove counts down the cooking time in hours and minutes. It shows the same time as the bar over the stove.
- When the food is done, the timer and the light on the hood blink green until you take it.
- When cooking stops, the flames go out and the fan slows to a stop.

## Getting it

- **Craft it** at the workbench. The recipe shows once you reach Production level 4. It takes 6 Scrap Metal, 3 Fine Sheet Metal, 3 Wire, 2 Electronic Components and 2 Iron Rod.
- **Buy it** before the disaster for 240, in the furniture shops that sell the Large Stove. Each shop has one.

You can change all of this. Taking the stove down gives back about half of its materials by default.

**Test buttons**: with Cheat Menu installed, its Mod tests tab gets two buttons. One lists the numbers the stove is using. The other unlocks the recipe right away.

## Works with other mods

- **Cooking Hub** works with the stove. Before Cooking level 3, its queue still cooks one dish at a time on it. To make two, put the ingredients in the pot yourself. Cooking Hub 0.9.16 or newer can add fuel to the stove when its backup is on, and starts queued dishes on it while the power is out.
- **Stacking** works with the stove too.

## Settings

Settings live in `BepInEx\config\com.dev.survivallog.kitchenexpanded.cfg`, created the first time the game starts with the mod. Change them in game on the Mod Manager's Mods screen, or edit the file while the game is closed. See [CONFIG.md](CONFIG.md) for every setting.

## Save safety

The game saves the Professional Stove as a Large Stove, and the mod turns it back when the save loads. Without the mod, your Professional Stoves become Large Stoves and the save still loads. Each stove's fuel backup switch is saved with it.

## Uninstall

A Professional Stove Package in a bag or in storage would be lost without the mod, so do this first:

1. Turn on `UninstallPrep` (on the Mods screen, or in the config file while the game is closed).
2. Load your save. Every Professional Stove Package, wherever it is, becomes a Large Stove Package, and the shops stop selling the stove. `BepInEx\LogOutput.log` says what was changed.
3. Save the game. Do steps 2 and 3 for each save you want to keep, then quit.

Then delete `KitchenExpanded.dll` from the `BepInEx\plugins` folder. To remove its settings too, also delete `com.dev.survivallog.kitchenexpanded.cfg` from `BepInEx\config`.

The Professional Stove has a Christmas look. It works like the Christmas looks in the game: pick it in the Renovation tab of Planning Mode. You need the game's free Christmas DLC, Survival Log: Christmas at World's End, and to claim its Christmas Furniture Skins in your save.

The mod comes in English, Chinese, Korean, Japanese, Russian, French and Spanish. Korean, Japanese, Russian, French and Spanish are machine translations. The stove's name and description follow the game's language pack. The game has no French pack, so French covers only the mod's settings, once you pick it in Exiled's Toolkit's `Language` setting.

## Requirements

- Survival Log 1.3.25706.
- BepInEx for Survival Log.
- [Exiled's Toolkit](https://github.com/AnExiledDev/SurvivalLog-ExiledToolkit) 0.55.0 or newer. Kitchen Expanded does not load without it. It applies settings changed on the Mod Manager's Mods screen without a restart.
- Optional: [Mod Manager](https://www.nexusmods.com/survivallog/mods/73). With it, you can change every setting in game on its Mods screen and see what each one does, without opening the config file. The stove's materials and what it gives back when taken down show as item cards with the item's picture and name: pick an item from a list and set how many, with no item ids to look up.

## Install

1. Install the [BepInEx Pack for Survival Log](https://www.nexusmods.com/survivallog/mods/12) (if no other mods were installed before, start the game once so BepInEx finishes setup, then quit).
2. Install Exiled's Toolkit. Download `ExiledToolkit-x.y.z.zip` from [its latest release](https://github.com/AnExiledDev/SurvivalLog-ExiledToolkit/releases/latest) or from [Nexus Mods](https://www.nexusmods.com/survivallog/mods/61), and extract it into the game folder (the folder with `SurvivalLog.exe`).
3. Download `KitchenExpanded-x.y.z.zip` from the [latest release](https://github.com/AnExiledDev/SurvivalLog-KitchenExpanded/releases/latest) or from [Nexus Mods](https://www.nexusmods.com/survivallog/mods/175) and extract it into the game folder too. It puts `KitchenExpanded.dll` in `BepInEx/plugins`.

## Configuration

See [CONFIG.md](CONFIG.md).

## Feedback and bug reports

Found a bug, have an idea, or something feels off? Come say hi in the [unofficial modding Discord for Survival Log](https://discord.gg/pDrQtqbZgb). When reporting a bug, attach `BepInEx\LogOutput.log`.

To reach me directly, message `exiled.dev` on Discord. You can find me in the [unofficial modding Discord](https://discord.gg/pDrQtqbZgb) and the [official Survival Log Discord](https://discord.gg/MZGg4gQAUe). I'm also on X as [@AnExiledDev](https://x.com/AnExiledDev).

## License

MIT
