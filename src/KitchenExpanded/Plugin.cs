using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using ExiledToolkit;
using ExiledToolkit.Game;
using HarmonyLib;
using KitchenExpanded.Adapters;
using KitchenExpanded.Core;

namespace KitchenExpanded;

[BepInPlugin(Guid, "Kitchen Expanded", Version)]
[BepInDependency(ToolkitGuid, ToolkitVersion)]
public sealed class Plugin : BasePlugin
{
    internal const string Guid = "com.dev.survivallog.kitchenexpanded";
    private const string Version = "0.3.0";

    /// <summary>Exiled's Toolkit: applies each setting as soon as it changes, and reads the game's singletons safely.</summary>
    private const string ToolkitGuid = "com.dev.survivallog.exiledtoolkit";
    private const string ToolkitVersion = ">=0.55.0";

    public override void Load()
    {
        _uninstallPrep = Config.Bind("Uninstall", "UninstallPrep", false,
            "Turn this on before you remove Kitchen Expanded, then load your save. Every Professional Stove Package becomes a Large Stove Package, in your bags, in storage, on the floor and anywhere else in the save, and the shops stop selling the stove. Stoves you have placed or packed up are always saved as Large Stoves, so they are already safe. Then save the game, quit, and remove KitchenExpanded.dll. LogOutput.log lists what was changed. Turning this off again does not change the packages back.\n" +
            "移除厨房扩展模组之前请先打开此项，然后读取存档。背包、储物、地上以及存档里其他地方的商用灶台包裹都会变成大型燃气灶包裹，商店也不再出售商用灶台。已摆放和已打包的商用灶台本来就按大型燃气灶保存，不受影响。然后存档、退出游戏，再删除 KitchenExpanded.dll。改了哪些东西写在 LogOutput.log 里。再关掉此项，包裹也不会变回来。");

        _returnPercent = Config.Bind("Dismantle", "ReturnPercent", MaterialList.DefaultReturnPercent, new ConfigDescription(
            "How much of its materials a stove gives back when you take it down, as a percent of its recipe. 50 is about half, like other furniture in the game. 0 gives nothing back and 100 gives back everything. The total is rounded down, but it is always at least one item unless this is 0. A stove whose Returns list is filled in gives back that list instead.\n" +
            "拆除灶台时返还多少材料，按配方的百分比计。50 约为一半，和普通家具一样。0 什么都不返还，100 全部返还。总数向下取整，但只要不是 0，至少返还一件。填了 Returns 清单的灶台按清单返还。",
            new AcceptableValueRange<int>(0, 100)));
        foreach (var kind in StoveRows.All) BindSettings(kind);

        // The Mod Manager asks right after it writes a value, before the live watch has copied it over, so read the
        // config itself.
        ModManagerAnswers.Settings = () => StoveRows.All.Select(kind => _reads[kind]()).ToList();
        LiveSettings.Watch(_uninstallPrep, isOn =>
        {
            UninstallPrep.Set(isOn);
            if (isOn) Log.LogInfo("Uninstall prep is on: load a save to turn the stove packages into Large Stove Packages");
        });

        var tables = new StoveTables(message => Log.LogInfo(message));
        var hooks = new PatchKit(new Harmony(Guid), Warn);

        var backups = new BackupSwitches();

        SavePatches.Apply(hooks, backups);
        StovePower.Apply(hooks, backups);
        TableWakes.Apply(hooks);
        ShopStock.Apply(hooks);
        UninstallPrep.Apply(hooks);
        CookingPatches.Apply(hooks);
        StoveModel.Apply(hooks, message => Log.LogInfo(message));
        StoveRigs.Apply(hooks, message => Log.LogError(message));

        StoveTicker.Log = message => Log.LogError(message);
        UninstallPrep.Log = message => Log.LogInfo(message);
        StovePage.Start(message => Log.LogInfo(message), message => Log.LogWarning(message));

        var iconPlaced = false;

        StoveTicker.Check = now =>
        {
            // The icons' folder is only known once the game runs.
            if (!iconPlaced)
            {
                iconPlaced = true;
                StoveIcon.Place();
            }

            StoveIcon.Report(message => Log.LogInfo(message));
            StoveRigs.Animate();
            tables.Tick(now);
            UninstallPrep.Tick();
            StovePage.KeepInstalled(now);
        };
        AddComponent<StoveTicker>();
        Log.LogInfo($"Kitchen Expanded {Version} loaded");
    }

    /// <summary>A hook that could not be placed is an error, so the Mod Manager can show the mod may need an update.</summary>
    private void Warn(string message)
    {
        if (HookFailure.Is(message)) Log.LogError(message);
        else Log.LogWarning(message);
    }

    /// <summary>One section of settings per stove. Every one applies live: the stove's rows are rewritten when one changes.</summary>
    private void BindSettings(StoveKind kind)
    {
        var section = kind.Section;
        var name = kind.Name;
        var chinese = kind.Title.Zh;
        var defaults = kind.Defaults;
        var listTags = new[] { "ModManager.Control=ItemCounts", $"ModManager.MaxKinds={MaterialList.MostKinds}", $"ModManager.MaxCount={MaterialList.MostOfOne}" };

        var ingredients = Config.Bind(section, "MaxIngredients", defaults.MaxIngredients, new ConfigDescription(
            $"How many ingredients the {name} holds at once. The game's stoves hold 5. Large foods can fill the pot's space before you reach the number.\n" +
            $"{chinese}一次最多放多少份食材。游戏里的灶台最多 5 份。食材太大时，可能还没到这个数，锅里的格子就先满了。",
            new AcceptableValueRange<int>(1, 20)));
        var speed = Config.Bind(section, "CookSpeed", defaults.CookSpeed, new ConfigDescription(
            $"How fast the {name} cooks. The Large Stove is 1.2, and 2 cooks twice as fast as 1. Applies from the next pot.\n" +
            $"{chinese}的烹饪速度。大型燃气灶是 1.2，2 比 1 快一倍。从下一锅开始生效。",
            new AcceptableValueRange<float>(0.5f, 10f)));
        var quality = Config.Bind(section, "QualityBonus", defaults.QualityBonus, new ConfigDescription(
            $"How much the {name} adds to the quality of what it cooks. The Large Stove adds 5.\n" +
            $"{chinese}做出的菜增加多少品质。大型燃气灶增加 5。",
            new AcceptableValueRange<int>(0, 100)));
        var power = Config.Bind(section, "PowerUse", defaults.PowerUse, new ConfigDescription(
            $"How much power the {name} draws while it cooks on electricity. The Electric Oven draws {StoveRows.ElectricOvenPower}, the most of any electric cooker in the game. 0 draws nothing, but the stove still needs the power on.\n" +
            $"{chinese}用电烹饪时的耗电量。电烤箱是 {StoveRows.ElectricOvenPower}，是游戏里耗电最多的烹饪电器。0 表示不耗电，但仍然要有电才能用。",
            new AcceptableValueRange<int>(0, 200)));
        var fuel = Config.Bind(section, "FuelUse", defaults.FuelUse, new ConfigDescription(
            $"How fast the {name} burns fuel when its fuel backup is on and the power is out. The Large Stove is 0.45. 0 burns nothing, but there still has to be fuel in the stove.\n" +
            $"{chinese}打开备用燃料后，停电时消耗燃料的速度。大型燃气灶是 0.45。0 表示不消耗，但灶里仍然要有燃料。",
            new AcceptableValueRange<float>(0f, 5f)));
        var dishes = Config.Bind(section, "DishesAtOnce", defaults.Dishes, new ConfigDescription(
            $"How many different dishes the {name} can make in one go before Cooking level 3. From level 3 the game lets every stove make as many as the ingredients allow. 1 makes it work like any other stove.\n" +
            $"烹饪等级不到 3 级时，{chinese}一次最多能做几道不同的菜。到 3 级后，游戏里所有灶台都能按食材做出多道菜。1 表示和普通灶台一样。",
            new AcceptableValueRange<int>(1, 10)));
        var sideBySide = Config.Bind(section, "CookSideBySide", defaults.SideBySide,
            $"When the {name} makes several dishes, they cook at the same time, so the pot takes as long as the slowest dish. Turn this off to add up the time of every dish, like the game's stoves do. Applies from the next pot.\n" +
            $"{chinese}一次做多道菜时，所有菜同时烹饪，总时间等于最慢的那道菜。关闭后会把每道菜的时间加起来，和游戏里的灶台一样。从下一锅开始生效。");
        var materials = Config.Bind(section, StoveChoices.MaterialsKey, defaults.Materials, new ConfigDescription(
            $"What crafting a {name} Package takes, written as item id:count pairs split by commas. Up to {MaterialList.MostKinds} different items, up to {MaterialList.MostOfOne} of each. A list the game cannot use (an unknown item, a dye, or the same materials as another recipe) falls back to the default, and LogOutput.log says why.\n" +
            $"制作{chinese}包裹所需的材料，写成「物品id:数量」，用逗号隔开。最多 {MaterialList.MostKinds} 种物品，每种最多 {MaterialList.MostOfOne} 个。游戏用不了的清单（物品不存在、含有染料，或和别的配方材料相同）会改用默认值，原因写在 LogOutput.log 里。",
            null, listTags.Append($"ModManager.Makes={kind.Ids.Item}").ToArray<object>()));
        var returns = Config.Bind(section, StoveChoices.ReturnsKey, defaults.Returns, new ConfigDescription(
            $"What a {name} gives back when you take it down, written like Materials. Left blank, it gives back the share of its materials set by ReturnPercent (under Dismantle). {MaterialList.NoItems} gives nothing back. A list gives back exactly what it names, and it can name any items. Up to {MaterialList.MostKinds} different items, up to {MaterialList.MostOfOne} of each. If the list cannot be read or names an item that does not exist, the stove gives back the ReturnPercent share instead, and LogOutput.log says why.\n" +
            $"拆除{chinese}时返还的物品，写法和 Materials 一样。留空时按 Dismantle 下的 ReturnPercent 返还一部分材料。写 {MaterialList.NoItems} 什么都不返还。写清单就照清单返还，可以是任何物品。最多 {MaterialList.MostKinds} 种物品，每种最多 {MaterialList.MostOfOne} 个。清单无法读取或里面有不存在的物品时，会改按 ReturnPercent 返还，原因写在 LogOutput.log 里。",
            null, listTags.Concat(new[] { "ModManager.AutoWhenBlank", $"ModManager.ReturnsOf={StoveChoices.MaterialsKey}" }).ToArray<object>()));
        var level = Config.Bind(section, "CraftLevel", defaults.CraftLevel, new ConfigDescription(
            $"The Production level you need to craft the {name}. Its recipe shows at the workbench once you reach it.\n" +
            $"制作{chinese}需要的生产等级。达到后配方就会出现在工作台。",
            new AcceptableValueRange<int>(StoveRows.LowestCraftLevel, StoveRows.TopCraftLevel)));
        var price = Config.Bind(section, "ShopPrice", defaults.ShopPrice, new ConfigDescription(
            $"What the furniture shops ask for a {name} before the disaster. The Large Stove costs 80 there.\n" +
            $"灾难前家具店卖{chinese}的价格。大型燃气灶在那里卖 80。",
            new AcceptableValueRange<int>(0, 9999)));
        var stock = Config.Bind(section, "ShopStock", defaults.ShopStock, new ConfigDescription(
            $"How many {name}s each furniture shop has for sale before the disaster. These are the shops that sell the Large Stove. 0 takes them off the shelves. If a shop already has more than this, its stock drops to this number. Stoves you already bought stay yours.\n" +
            $"灾难前每家家具店有几台{chinese}出售，也就是出售大型燃气灶的那些商店。0 表示不卖。商店已有的存货比这个数多时，会减到这个数。已经买下的不受影响。",
            new AcceptableValueRange<int>(0, 20)));

        // Uninstall prep holds the stock at 0, so the shops stop listing the stove.
        StoveSettings Read() => new(ingredients.Value, speed.Value, quality.Value, fuel.Value, dishes.Value, sideBySide.Value, materials.Value, level.Value, price.Value, _uninstallPrep!.Value ? 0 : stock.Value, _returnPercent!.Value, returns.Value, power.Value);

        _reads[kind] = Read;

        LiveSettings.Watch(() =>
        {
            CurrentSettings.Set(kind, Read());
            TableWakes.Wake();
        }, ingredients, speed, quality, power, fuel, dishes, sideBySide, materials, returns, level, price, stock, _uninstallPrep!, _returnPercent!);
    }

    private ConfigEntry<bool>? _uninstallPrep;
    private ConfigEntry<int>? _returnPercent;
    private readonly System.Collections.Generic.Dictionary<StoveKind, System.Func<StoveSettings>> _reads = new();
}
