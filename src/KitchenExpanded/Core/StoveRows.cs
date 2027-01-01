using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Kit;

namespace KitchenExpanded.Core;

public enum Table
{
    Item,
    Furniture,
    Cook,
    Recipe,
    Action,
    Effect,
}

/// <summary>One field to set on a row, by the name the table gives it: an int, a float, a string, a bool or an int[] list.</summary>
public sealed record RowField(string Name, object Value);

/// <summary>A row to add: a copy of the stock row <paramref name="CopyFrom"/> under <paramref name="Id"/>, with these fields changed.</summary>
public sealed record RowPlan(Table Table, int Id, int CopyFrom, IReadOnlyList<RowField> Fields);

/// <summary>A text key the rows point at, and the line written under it in each language.</summary>
public sealed record Text(string Key, FilledPhrase Line)
{
    public Text(string key, Phrase phrase)
        : this(key, phrase.With())
    {
    }

    public string En => Line.En;

    public string Zh => Line.Zh;
}

public sealed record StovePlan(IReadOnlyList<RowPlan> Rows, IReadOnlyList<Text> Lines);

/// <summary>What the game's tables hold at one id, as far as writing our rows is concerned.</summary>
public enum Slot
{
    Empty,
    Ours,
    Stock,
}

/// <summary>
/// The stove and the table rows that make it. Each row is a copy of the Large Stove's, so ours fits the same spots,
/// installs the same way and cooks the same recipes. How much it holds and how fast it cooks are in its cook row.
/// </summary>
public static class StoveRows
{
    /// <summary>The game's Large Stove.</summary>
    public static readonly RowIds LargeGas = new(Item: 14051, Furniture: 55000, Cook: 4, Recipe: 347, Action: 100014051, Effect: 100014051);

    /// <summary>The Large Stove's prefab, which every model is built on.</summary>
    public const string LargeGasPrefab = "P_GasStoves_001_S1_M002";

    // The Large Stove's coloured packages and recipes run one per dye from these (game 1.2.24806).
    public const int LargeGasDyedItem = 14422;
    public const int LargeGasDyedRecipe = 1321;

    /// <summary>The mod's own folder of icons, below WebUI.</summary>
    public const string WebIconFolder = "Res/Mods/KitchenExpanded";

    /// <summary>
    /// The Production levels a recipe can ask for. A new game starts at 1, and the game never hides a level 1 recipe, so
    /// the lowest is 2.
    /// </summary>
    public const int LowestCraftLevel = 2;
    public const int TopCraftLevel = 5;

    /// <summary>
    /// The Electric Oven's power cost (furniture 802, game 1.2.25264), the most any of the game's electric cooking
    /// furniture draws. The microwaves draw 30, the Ration Press 20 and the small cookers 8 to 10.
    /// </summary>
    public const int ElectricOvenPower = 40;

    /// <summary>The cook types the game knows: 1 burns fuel, 2 runs on the base's power.</summary>
    public const int BurnsFuel = 1;
    public const int Electric = 2;

    /// <summary>The pre-disaster shops (Config_ShopFurniture) that sell the Large Stove.</summary>
    public static readonly IReadOnlyList<int> Shops = new[] { 1, 14, 15, 16 };

    // The ids are far above the ones the game uses (1.2.24806: furniture 90291, recipe 1760) and clear of the 960000s the
    // game keeps for itself.
    public static readonly StoveKind Professional = new()
    {
        Title = Texts.Professional.Name,
        Description = Texts.Professional.Description,
        Part = "Professional",
        Ids = new RowIds(Item: 980001, Furniture: 980001, Cook: 980, Recipe: 98001, Action: 100980001, Effect: 100980001),
        ResName = "P_KitchenExpanded_ProfessionalStove",
        ModelFile = "ProfessionalStove.glb",
        IconFile = "UI_Item_Icon_ProfessionalStove.png",
        // The Large Stove holds 5, cooks at 1.2, adds 5 to quality and burns 0.45. It draws what the Electric Oven draws.
        Defaults = new StoveSettings(
            MaxIngredients: 10,
            CookSpeed: 1.5f,
            QualityBonus: 5,
            FuelUse: 0.45f,
            Dishes: 2,
            SideBySide: true,
            Materials: "20004:6, 20360:3, 20104:3, 20210:2, 20361:2",
            CraftLevel: 4,
            ShopPrice: 240,
            ShopStock: 1,
            PowerUse: ElectricOvenPower),
    };

    public static readonly IReadOnlyList<StoveKind> All = new[] { Professional };

    /// <summary>The stove that cooks by this cook row, or null for any other stove. Asked every frame a stove cooks, so it makes nothing.</summary>
    public static StoveKind? OfCookRow(int cook)
    {
        for (var i = 0; i < All.Count; i++)
            if (All[i].Ids.Cook == cook) return All[i];

        return null;
    }

    /// <summary>The stove placed as this furniture, or null for any other. Asked for every piece of furniture, so it makes nothing.</summary>
    public static StoveKind? OfFurniture(int furniture)
    {
        for (var i = 0; i < All.Count; i++)
            if (All[i].Ids.Furniture == furniture) return All[i];

        return null;
    }

    /// <summary>
    /// Whether a furniture save is one of the stoves, standing or packed, from its ids alone. The save hooks run for
    /// every furniture in the game, so they check this before reading the rest of the save. It says yes to exactly the
    /// saves <see cref="SaveTwin.ToStock"/> can change.
    /// </summary>
    public static bool HasStove(int agentConfigId, bool isBagFurniture, int bagFurnitureConfigId) =>
        OfFurniture(agentConfigId) != null || (isBagFurniture && OfFurniture(bagFurnitureConfigId) != null);

    /// <summary>The key the game files a recipe under: its materials, sorted.</summary>
    public static string MaterialKey(IEnumerable<int> materials) => string.Join(",", materials.OrderBy(id => id));

    /// <param name="materials">The recipe's materials, each id once per piece.</param>
    /// <param name="settings">The cooking numbers, level and price to write.</param>
    /// <param name="givenBack">What taking it down gives back; when left out, the settings' Return percent share of the materials.</param>
    public static StovePlan Plan(StoveKind kind, IReadOnlyList<int> materials, StoveSettings settings, IReadOnlyList<int>? givenBack = null)
    {
        var ids = kind.Ids;
        var package = kind.Key("Package");
        var name = kind.Key("Name");
        var des = kind.Key("Des");
        var unpack = kind.Key("Unpack");
        var unpacking = kind.Key("Unpacking");

        var lines = kind.Lines;

        string Zh(string key) => lines.First(line => line.Key == key).Zh;

        var rows = new List<RowPlan>
        {
            new RowPlan(Table.Recipe, ids.Recipe, kind.Stock.Recipe, new[]
            {
                new RowField("ID", ids.Recipe),
                new RowField("ShopName", package),
                new RowField("ShopName_Local", Zh(package)),
                new RowField("ProductID", new[] { ids.Item }),
                new RowField("MaterialList", materials.ToArray()),
                new RowField("perfect_item_id", materials.ToArray()),
                // The Production level that shows it at the workbench and lets it be crafted.
                new RowField("show_level", settings.CraftLevel),
                new RowField("craft_level", settings.CraftLevel),
            }),
            new RowPlan(Table.Item, ids.Item, kind.Stock.Item, new[]
            {
                new RowField("ID", ids.Item),
                new RowField("ItemName", package),
                new RowField("ItemName_Local", Zh(package)),
                new RowField("TargetFurnitureID", ids.Furniture),
                new RowField("UseAction", ids.Action),
                new RowField("WebIcon", kind.WebIcon),
            }),
            new RowPlan(Table.Action, ids.Action, kind.Stock.Action, new[]
            {
                new RowField("ID", ids.Action),
                new RowField("Name", unpack),
                new RowField("Name_Local", Zh(unpack)),
                new RowField("NameDoing", unpacking),
                new RowField("NameDoing_Local", Zh(unpacking)),
                new RowField("EffectConfigID", ids.Effect),
                new RowField("WebIcon", kind.WebIcon),
            }),
            new RowPlan(Table.Effect, ids.Effect, kind.Stock.Effect, new[]
            {
                new RowField("ID", ids.Effect),
            }),
            new RowPlan(Table.Cook, ids.Cook, kind.Stock.Cook, new[]
            {
                new RowField("ID", ids.Cook),
                new RowField("MaxFoodCount", settings.MaxIngredients),
                new RowField("SpeedRate", settings.CookSpeed),
                new RowField("QualityBonus", settings.QualityBonus),
                // It cooks on the base's power. The fuel slots and rate copied from the Large Stove stay for the backup.
                new RowField("CookType", Electric),
                new RowField("FuelRate", settings.FuelUse),
            }),
            new RowPlan(Table.Furniture, ids.Furniture, kind.Stock.Furniture, new[]
            {
                new RowField("ID", ids.Furniture),
                new RowField("Name", name),
                new RowField("Name_Local", Zh(name)),
                new RowField("Des", des),
                new RowField("Des_Local", Zh(des)),
                new RowField("CookFurnitureID", ids.Cook),
                new RowField("ResName", kind.ResName),
                new RowField("ICON", kind.WebIcon),
                new RowField("FurniturePrice", settings.ShopPrice),
                // A power user the way the Electric Oven is: it draws only while it cooks, and the power panel lists it.
                new RowField("IsElectrical", true),
                new RowField("ElectricalType", 1),
                new RowField("PowerMode", 1),
                new RowField("PowerCost", settings.PowerUse),
                // What taking it down gives back. The copied row would give the Large Stove's parts.
                new RowField("RemoveGet", (givenBack ?? MaterialList.GivenBack(materials, settings.ReturnPercent)).ToArray()),
            }),
        };

        return new StovePlan(rows, lines);
    }

    /// <summary>
    /// Why the plan cannot be written, or nothing if it can. Writing is all or nothing: a stove missing its recipe or
    /// its cook row is worse than no stove, and a row of the game's at one of our ids must never be replaced.
    /// </summary>
    /// <param name="recipeUsing">The id of another recipe made of these materials in any order, or null.</param>
    public static List<string> Problems(StovePlan plan, Func<Table, int, Slot> slotAt, Func<IReadOnlyList<int>, int?> recipeUsing)
    {
        var problems = new List<string>();

        foreach (var row in plan.Rows)
        {
            if (slotAt(row.Table, row.CopyFrom) == Slot.Empty) problems.Add($"{row.Table} {row.CopyFrom}, the row to copy, is missing");

            if (slotAt(row.Table, row.Id) == Slot.Stock) problems.Add($"{row.Table} {row.Id} is already used by the game");

            if (row.Fields.FirstOrDefault(field => field.Name == "MaterialList")?.Value is int[] materials && recipeUsing(materials) is int other)
                problems.Add($"Recipe {other} already uses the same materials, so only one of the two could be crafted");
        }

        return problems;
    }
}
