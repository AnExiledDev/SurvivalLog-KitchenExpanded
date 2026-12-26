# Kitchen Expanded settings

Settings live in `BepInEx\config\com.dev.survivallog.kitchenexpanded.cfg`, created the first time the game starts with the mod. Change them in game on the Mod Manager's Mods screen, where they take effect at once, or edit the file while the game is closed. Delete the file to get the defaults back.

## ProfessionalStove

On the Mod Manager's Mods screen (0.14.0 or newer), `Materials` and `Returns` show as item cards you pick from every item in the game, and the screen says when the stove cannot use a list.

| Setting | Default | What it does |
| --- | --- | --- |
| `MaxIngredients` | `10` | How many ingredients the stove holds at once. The Large Stove holds 5. Large foods can fill the pot's space before you reach the number. Any value from `1` to `20`. |
| `CookSpeed` | `1.5` | How fast the stove cooks. The Large Stove is `1.2`, and `2` cooks twice as fast as `1`. Applies from the next pot. Any value from `0.5` to `10`. |
| `QualityBonus` | `5` | How much the stove adds to the quality of what it cooks. The Large Stove adds 5. Any value from `0` to `100`. |
| `PowerUse` | `40` | How much power the stove draws while it cooks on electricity. The Electric Oven draws 40, the most of any electric cooker in the game. `0` draws nothing, but the stove still needs the power on. Any value from `0` to `200`. |
| `FuelUse` | `0.45` | How fast the stove burns fuel when its fuel backup is on and the power is out. The Large Stove is `0.45`. `0` burns nothing, but there still has to be fuel in the stove. Any value from `0` to `5`. |
| `DishesAtOnce` | `2` | How many different dishes the stove can make in one go before Cooking level 3. From level 3 the game lets every stove make as many as the ingredients allow. `1` makes it work like any other stove. Any value from `1` to `10`. |
| `CookSideBySide` | `true` | When the stove makes several dishes, they cook at the same time, so the pot takes as long as the slowest dish. Turn this off to add up the time of every dish, like the game's stoves do. Applies from the next pot. |
| `Materials` | `20004:6, 20360:3, 20104:3, 20210:2, 20361:2` | What crafting a Professional Stove Package takes, written as item id:count pairs split by commas. 20004 is Scrap Metal, 20104 Wire, 20210 Electronic Components, 20360 Fine Sheet Metal and 20361 Iron Rod. Up to 7 different items and up to 99 of each. A list the game cannot use (one it cannot read, an item that does not exist, a dye, or the same materials as another recipe) falls back to the default, with a line in `BepInEx\LogOutput.log` saying why. |
| `Returns` | blank | What the stove gives back when you take it down, written like `Materials`. Left blank, it gives back the share of its materials set by `ReturnPercent`. `none` gives nothing back. A list gives back exactly what it names, and it can name any item in the game. Up to 7 different items and up to 99 of each. A list the game cannot use gives back the `ReturnPercent` share instead, with a line in `BepInEx\LogOutput.log` saying why. |
| `CraftLevel` | `4` | The Production level you need to craft the stove. Its recipe shows at the workbench once you reach it. Any value from `2` to `5`. |
| `ShopPrice` | `240` | What the furniture shops ask for the stove before the disaster. The Large Stove costs 80 there. Any value from `0` to `9999`. |
| `ShopStock` | `1` | How many each furniture shop has for sale before the disaster. These are the shops that sell the Large Stove. `0` takes the stove off the shelves. If a shop already has more than this, its stock drops to this number. Stoves you already bought stay yours. Any value from `0` to `20`. |

## Dismantle

| Setting | Default | What it does |
| --- | --- | --- |
| `ReturnPercent` | `50` | How much of its materials the stove gives back when you take it down, as a percent of its recipe. `50` is about half, like other furniture in the game. `0` gives nothing back and `100` gives back everything. The total is rounded down, but it is always at least one item unless this is `0`. If `Returns` is filled in, the stove gives back that list instead. Any value from `0` to `100`. |

## Uninstall

| Setting | Default | What it does |
| --- | --- | --- |
| `UninstallPrep` | `false` | Turn this on before you remove the mod, then load your save. Every Professional Stove Package, in bags, in storage, on the floor and anywhere else in the save, becomes a Large Stove Package, and the shops stop selling the stove. Placed and packed stoves are always saved as Large Stoves, so they are already safe. Then save the game, quit, and remove `KitchenExpanded.dll`. `BepInEx\LogOutput.log` says what was changed. Turning it off again does not change the packages back. |
