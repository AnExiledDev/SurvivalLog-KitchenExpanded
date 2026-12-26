using KitchenExpanded.Core;
using Xunit;

namespace KitchenExpanded.Tests;

public class StoveRowsTests
{
    private static readonly StoveKind Stove = StoveRows.Professional;

    // The game's Large Stove recipe (347 in 1.2.24806).
    private static readonly int[] LargeGasMaterials = { 20004, 20004, 20004, 20104, 20104, 20360 };

    private static StovePlan Plan(StoveSettings? settings = null) => StoveRows.Plan(Stove, MaterialList.Standard(Stove.Defaults.Materials), settings ?? Stove.Defaults);

    private static RowPlan Row(StovePlan plan, Table table) => plan.Rows.Single(row => row.Table == table);

    private static object Field(StovePlan plan, Table table, string name) => Row(plan, table).Fields.Single(field => field.Name == name).Value;

    // The game follows recipe -> package -> unpack action -> effect, package -> furniture, and furniture -> cook row. One
    // wrong link makes a recipe that crafts a Large Stove, or a stove that cooks like one.
    [Fact]
    public void EveryLinkPointsAtTheStovesOwnRows()
    {
        var plan = Plan();

        Assert.Equal(new[] { Row(plan, Table.Item).Id }, (int[])Field(plan, Table.Recipe, "ProductID"));
        Assert.Equal(Row(plan, Table.Furniture).Id, Field(plan, Table.Item, "TargetFurnitureID"));
        Assert.Equal(Row(plan, Table.Action).Id, Field(plan, Table.Item, "UseAction"));
        Assert.Equal(Row(plan, Table.Effect).Id, Field(plan, Table.Action, "EffectConfigID"));
        Assert.Equal(Row(plan, Table.Cook).Id, Field(plan, Table.Furniture, "CookFurnitureID"));
    }

    [Fact]
    public void EachRowSetsItsOwnIdField()
    {
        Assert.All(Plan().Rows, row => Assert.Equal(row.Id, row.Fields.Single(field => field.Name == "ID").Value));
    }

    // From the Data Dump (game 1.2.24806): the Large Stove is furniture 55000, package 14051, recipe 347 and cook row 4.
    [Fact]
    public void EachRowCopiesTheLargeGasStovesUnderANewId()
    {
        var plan = Plan();

        Assert.Equal(347, Row(plan, Table.Recipe).CopyFrom);
        Assert.Equal(14051, Row(plan, Table.Item).CopyFrom);
        Assert.Equal(55000, Row(plan, Table.Furniture).CopyFrom);
        Assert.Equal(4, Row(plan, Table.Cook).CopyFrom);
        Assert.Equal(100014051, Row(plan, Table.Action).CopyFrom);
        Assert.Equal(100014051, Row(plan, Table.Effect).CopyFrom);
        Assert.All(plan.Rows, row => Assert.NotEqual(row.CopyFrom, row.Id));
    }

    [Fact]
    public void TheCookingNumbersGoIntoTheCookRow()
    {
        var plan = Plan(Stove.Defaults with { MaxIngredients = 13, CookSpeed = 2.25f, QualityBonus = 17, FuelUse = 0.8f });

        Assert.Equal(13, Field(plan, Table.Cook, "MaxFoodCount"));
        Assert.Equal(2.25f, Field(plan, Table.Cook, "SpeedRate"));
        Assert.Equal(17, Field(plan, Table.Cook, "QualityBonus"));
        Assert.Equal(0.8f, Field(plan, Table.Cook, "FuelRate"));
    }

    [Fact]
    public void TheLevelAndPriceGoIntoTheRows()
    {
        var plan = Plan(Stove.Defaults with { CraftLevel = 3, ShopPrice = 75 });

        Assert.Equal((3, 3), ((int)Field(plan, Table.Recipe, "show_level"), (int)Field(plan, Table.Recipe, "craft_level")));
        Assert.Equal(75, Field(plan, Table.Furniture, "FurniturePrice"));
    }

    // The stove runs on the base's power: cook type 2 is the one the game checks the power for and never burns fuel on.
    [Fact]
    public void TheStoveCooksOnPowerAndKeepsItsBackupFuelRate()
    {
        var plan = Plan();

        Assert.Equal(StoveRows.Electric, Field(plan, Table.Cook, "CookType"));
        Assert.Equal(0.45f, Field(plan, Table.Cook, "FuelRate"));
    }

    // A furniture row draws power only with IsElectrical on, and the power panel lists it like the Electric Oven.
    [Fact]
    public void ThePowerUseGoesIntoTheFurnitureRow()
    {
        var plan = Plan(Stove.Defaults with { PowerUse = 55 });

        Assert.True((bool)Field(plan, Table.Furniture, "IsElectrical"));
        Assert.Equal(1, Field(plan, Table.Furniture, "ElectricalType"));
        Assert.Equal(1, Field(plan, Table.Furniture, "PowerMode"));
        Assert.Equal(55, Field(plan, Table.Furniture, "PowerCost"));
    }

    // Every stove in the game stops at 5 ingredients and the best cooks at 1.2, so ours has to beat both. It draws what
    // the Electric Oven draws, the most of the game's electric cookers.
    [Fact]
    public void TheDefaultsAreAsDesigned()
    {
        Assert.Equal(new StoveSettings(10, 1.5f, 5, 0.45f, 2, true, "20004:6, 20360:3, 20104:3, 20210:2, 20361:2", 4, 240, 1, PowerUse: 40), Stove.Defaults);
        Assert.InRange(Stove.Defaults.CraftLevel, StoveRows.LowestCraftLevel, StoveRows.TopCraftLevel);
    }

    [Fact]
    public void TheMaterialsAreTheOnesGiven()
    {
        var plan = StoveRows.Plan(Stove, new[] { 20102, 20104, 20104 }, Stove.Defaults);

        Assert.Equal(new[] { 20102, 20104, 20104 }, (int[])Field(plan, Table.Recipe, "MaterialList"));
        Assert.Equal(new[] { 20102, 20104, 20104 }, (int[])Field(plan, Table.Recipe, "perfect_item_id"));
    }

    // Two recipes with one key are filed as one, and only one of them shows at the workbench.
    [Fact]
    public void TheDefaultRecipeIsNotTheLargeGasStoves()
    {
        Assert.NotEqual(StoveRows.MaterialKey(LargeGasMaterials), StoveRows.MaterialKey(MaterialList.Standard(Stove.Defaults.Materials)));
    }

    [Fact]
    public void NoTwoStovesShareAnIdInAnyTable()
    {
        var rows = StoveRows.All.SelectMany(kind => StoveRows.Plan(kind, MaterialList.Standard(kind.Defaults.Materials), kind.Defaults).Rows).Select(row => (row.Table, row.Id)).ToList();

        Assert.Equal(rows.Count, rows.Distinct().Count());
    }

    [Fact]
    public void AStoveIsFoundByItsCookRowAndTheGamesStovesAreNot()
    {
        Assert.Equal(Stove, StoveRows.OfCookRow(Row(Plan(), Table.Cook).Id));
        Assert.Null(StoveRows.OfCookRow(4));
    }

    // GetLocalTxt shows the key itself when it is missing, and the _Local fields hold the Chinese text directly.
    [Fact]
    public void EveryTextKeyHasEnglishAndChineseAndEachLocalFieldMatchesItsKey()
    {
        var plan = Plan();
        var texts = plan.Lines.ToDictionary(text => text.Key);

        foreach (var row in plan.Rows)
        {
            foreach (var field in row.Fields.Where(field => field.Name.EndsWith("_Local")))
            {
                var key = (string)row.Fields.Single(other => other.Name == field.Name[..^"_Local".Length]).Value;

                Assert.True(texts.ContainsKey(key), $"{row.Table}.{field.Name}: no text for {key}");
                Assert.Equal(texts[key].Zh, field.Value);
            }
        }

        Assert.All(plan.Lines, text =>
        {
            Assert.False(string.IsNullOrWhiteSpace(text.En));
            Assert.False(string.IsNullOrWhiteSpace(text.Zh));
        });
    }

    [Fact]
    public void NoTextKeyIsUsedTwice()
    {
        var keys = StoveRows.All.SelectMany(kind => kind.Lines).Select(text => text.Key).ToList();

        Assert.Equal(keys.Count, keys.Distinct().Count());
    }

    [Fact]
    public void TheFurnitureThePackageAndTheUnpackActionShowOneIcon()
    {
        var plan = Plan();

        Assert.StartsWith("../../Res/", Stove.WebIcon);
        Assert.Equal(Stove.WebIcon, Field(plan, Table.Furniture, "ICON"));
        Assert.Equal(Stove.WebIcon, Field(plan, Table.Item, "WebIcon"));
        Assert.Equal(Stove.WebIcon, Field(plan, Table.Action, "WebIcon"));
    }

    [Fact]
    public void AGameWithAllTheRowsToCopyHasNoProblems()
    {
        Assert.Empty(StoveRows.Problems(Plan(), (table, id) => IsStock(table, id) ? Slot.Stock : Slot.Empty, NoOtherRecipe));
    }

    [Fact]
    public void RowsWeWroteEarlierCanBeWrittenAgain()
    {
        Assert.Empty(StoveRows.Problems(Plan(), (table, id) => IsStock(table, id) ? Slot.Stock : Slot.Ours, NoOtherRecipe));
    }

    [Fact]
    public void AGameRowAtOneOfOurIdsStopsTheWholeStove()
    {
        var problems = StoveRows.Problems(Plan(), (table, id) => IsStock(table, id) || (table == Table.Cook && id == Stove.Ids.Cook) ? Slot.Stock : Slot.Empty, NoOtherRecipe);

        Assert.Equal(new[] { $"Cook {Stove.Ids.Cook} is already used by the game" }, problems);
    }

    [Fact]
    public void AMissingRowToCopyIsReported()
    {
        var problems = StoveRows.Problems(Plan(), (table, id) => IsStock(table, id) && table != Table.Cook ? Slot.Stock : Slot.Empty, NoOtherRecipe);

        Assert.Equal(new[] { "Cook 4, the row to copy, is missing" }, problems);
    }

    [Fact]
    public void AnotherRecipeWithTheSameMaterialsStopsTheWholeStove()
    {
        var ours = StoveRows.MaterialKey(MaterialList.Standard(Stove.Defaults.Materials));
        var problems = StoveRows.Problems(Plan(), (table, id) => IsStock(table, id) ? Slot.Stock : Slot.Empty, materials => StoveRows.MaterialKey(materials) == ours ? 555 : null);

        Assert.Equal(new[] { "Recipe 555 already uses the same materials, so only one of the two could be crafted" }, problems);
    }

    // Taking a stove down gives back about half of what it was made from, so the Large Stove's parts never come out of ours.
    [Fact]
    public void TakingAStoveDownGivesBackHalfOfItsOwnMaterials()
    {
        var plan = StoveRows.Plan(Stove, new[] { 20102, 20102, 20102, 20104, 20210, 20210 }, Stove.Defaults);

        Assert.Equal(new[] { 20102, 20102, 20210 }, (int[])Field(plan, Table.Furniture, "RemoveGet"));
    }

    [Fact]
    public void TakingAStoveDownGivesBackWhatItIsHandedOrTheSetShare()
    {
        var materials = new[] { 20102, 20102, 20102, 20104, 20210, 20210 };
        var all = StoveRows.Plan(Stove, materials, Stove.Defaults with { ReturnPercent = 100 });
        var listed = StoveRows.Plan(Stove, materials, Stove.Defaults, new[] { 20312, 20312 });

        Assert.Equal(materials, (int[])Field(all, Table.Furniture, "RemoveGet"));
        Assert.Equal(new[] { 20312, 20312 }, (int[])Field(listed, Table.Furniture, "RemoveGet"));
    }

    [Fact]
    public void MaterialKeyIgnoresOrderButNotCount()
    {
        Assert.Equal(StoveRows.MaterialKey(new[] { 3, 1, 2, 1 }), StoveRows.MaterialKey(new[] { 1, 1, 2, 3 }));
        Assert.NotEqual(StoveRows.MaterialKey(new[] { 1, 2 }), StoveRows.MaterialKey(new[] { 1, 2, 2 }));
    }

    private static int? NoOtherRecipe(IReadOnlyList<int> materials) => null;

    private static bool IsStock(Table table, int id) => Plan().Rows.Any(row => row.Table == table && row.CopyFrom == id);
}
