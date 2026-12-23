using System.Collections.Generic;
using System.ComponentModel;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using KitchenExpanded.Core;
using Il2CppInts = Il2CppSystem.Collections.Generic.List<int>;
using ExiledToolkit.Game;

namespace KitchenExpanded.Adapters;

/// <summary>
/// Test buttons for Cheat Menu's Mod tests tab. Cheat Menu finds this class by its name, so neither mod needs the other.
/// Each method is one button: its DisplayName is the label and its Description the help, as "English\nChinese". What
/// it returns is shown in Cheat Menu's log.
/// </summary>
public static class DevCheats
{
    private const string NotInGame = "load a save first";

    [DisplayName("Show stoves\n查看新灶台")]
    [Description("Shows each stove the mod adds as the game has it now: how many ingredients it holds, cooking speed, quality, fuel use, price, and whether you can craft it.\n显示游戏当前记录的每台新灶台：能放多少食材、烹饪速度、品质、燃料消耗、价格，以及现在能不能制作。")]
    public static string ShowStoves()
    {
        var config = GameSingleton.Existing<ConfigManager>();
        var furniture = config?._Config_Furniture_Dict;
        var cooks = config?._Config_FurnitureCook_Dict;
        var recipes = config?._Config_ProductionList_Dict;
        var world = GameSingleton.Existing<BattleLogicWorld>();
        var tool = world?._ToolTableManager;
        var skills = world?._ProficiencyManager;

        if (furniture == null || cooks == null || recipes == null || tool == null || skills == null) return NotInGame;

        var level = skills.GetLevel(ProficiencyType.Production);
        var lines = new List<string> { $"Production level {level}" };

        foreach (var kind in StoveRows.All)
        {
            var ids = kind.Ids;

            if (!furniture.ContainsKey(ids.Furniture) || !cooks.ContainsKey(ids.Cook) || !recipes.ContainsKey(ids.Recipe))
            {
                lines.Add($"{kind.Name}: not in the game's tables yet (furniture {ids.Furniture}, recipe {ids.Recipe})");

                continue;
            }

            var cook = cooks[ids.Cook];
            var needed = recipes[ids.Recipe].craft_level;
            var canCraft = level >= needed || tool._CraftUnlockedProductionIds_k__BackingField?.Contains(ids.Recipe) == true;

            lines.Add($"{kind.Name}: furniture {ids.Furniture} using cook row {furniture[ids.Furniture].CookFurnitureID}, holds {cook.MaxFoodCount}, speed {cook.SpeedRate}, quality {cook.QualityBonus}, fuel {cook.FuelRate}, price {furniture[ids.Furniture].FurniturePrice}, recipe {ids.Recipe} {(canCraft ? "can be crafted" : $"needs Production level {needed}")}");
        }

        return string.Join("\n", lines);
    }

    [DisplayName("Unlock the recipe now\n立即解锁配方")]
    [Description("Unlocks the stove's recipe at the workbench now, whatever your Production level.\n不管生产等级多少，立即在工作台解锁新灶台的配方。")]
    public static string UnlockRecipe()
    {
        var tool = GameSingleton.Existing<BattleLogicWorld>()?._ToolTableManager;
        var recipes = GameSingleton.Existing<ConfigManager>()?._Config_ProductionList_Dict;

        if (tool == null || recipes == null) return NotInGame;

        var added = new List<string>();

        foreach (var kind in StoveRows.All)
        {
            if (!recipes.ContainsKey(kind.Ids.Recipe)) return $"{kind.Name}: recipe {kind.Ids.Recipe} is not in the game's tables yet";
            if (tool._CraftUnlockedProductionIds_k__BackingField?.Contains(kind.Ids.Recipe) == true) continue;

            var ids = new Il2CppInts();

            ids.Add(kind.Ids.Recipe);
            tool.AddProductionCraftUnlocks(ids);
            added.Add(kind.Name);
        }

        return added.Count == 0 ? "the recipe was already unlocked" : $"unlocked now: {string.Join(", ", added)}";
    }
}
