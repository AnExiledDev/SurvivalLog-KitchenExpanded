using KitchenExpanded.Core;
using Xunit;

namespace KitchenExpanded.Tests;

// The crafting card offers a colour only when a recipe of the plain recipe's materials plus one dye crafts a package of
// the same furniture, so the stove needs those rows, at ids nothing else uses, copied from the Large Stove of the same colour.
public class DyesTests
{
    private static readonly int[] Materials = { 20102, 20104, 20210, 20361 };

    private static Dictionary<string, object> Fields(RowPlan row) => row.Fields.ToDictionary(field => field.Name, field => field.Value);

    [Fact]
    public void EachColourRecipeIsThePlainMaterialsPlusItsOneDye()
    {
        foreach (var kind in StoveRows.All)
        foreach (var dye in Dyes.All)
        {
            var recipe = Fields(Dyes.Rows(kind, dye, Materials).Single(row => row.Table == Table.Recipe));

            Assert.Equal(Materials.Append(dye.Item), (int[])recipe["MaterialList"]);
            Assert.Equal(new[] { Dyes.Ids(kind.Ids, dye).Item }, (int[])recipe["ProductID"]);
        }
    }

    [Fact]
    public void EachColourPackageUnpacksIntoThePlainStoveThroughItsOwnAction()
    {
        foreach (var kind in StoveRows.All)
        foreach (var dye in Dyes.All)
        {
            var ids = Dyes.Ids(kind.Ids, dye);
            var rows = Dyes.Rows(kind, dye, Materials);
            var item = Fields(rows.Single(row => row.Table == Table.Item));
            var action = Fields(rows.Single(row => row.Table == Table.Action));

            Assert.Equal(kind.Ids.Furniture, item["TargetFurnitureID"]);
            Assert.Equal(ids.Action, item["UseAction"]);
            Assert.Equal(ids.Effect, action["EffectConfigID"]);
            Assert.NotEqual(kind.Ids.Action, ids.Action);
        }
    }

    [Fact]
    public void NoTwoRowsShareAnIdAndNoneTakesThePlainStovesId()
    {
        var plain = StoveRows.All.SelectMany(kind => new[] { (Table.Item, kind.Ids.Item), (Table.Recipe, kind.Ids.Recipe), (Table.Action, kind.Ids.Action), (Table.Effect, kind.Ids.Effect) });
        var dyed = StoveRows.All.SelectMany(kind => Dyes.All.SelectMany(dye => Dyes.Rows(kind, dye, Materials).Select(row => (row.Table, row.Id)))).ToList();

        Assert.Equal(dyed.Count, dyed.Distinct().Count());
        Assert.Empty(dyed.Intersect(plain));
    }

    // From the Data Dump: recipes 1321 to 1328 make packages 14422 to 14429, and 14429 unpacks through action 100014429.
    [Fact]
    public void TheRowsAreCopiedFromTheLargeStoveOfTheSameColour()
    {
        var sage = Dyes.StockIds(Dyes.All[0]);
        var ochre = Dyes.StockIds(Dyes.All[7]);

        Assert.Equal((14422, 1321), (sage.Item, sage.Recipe));
        Assert.Equal((14429, 1328, 100014429), (ochre.Item, ochre.Recipe, ochre.Action));
        Assert.Equal(20370, Dyes.All[7].Item);
    }

    [Fact]
    public void APackageIsNamedForItsColour()
    {
        var lines = Dyes.Lines(StoveRows.Professional, Dyes.All[3]);

        Assert.Equal("Dusk Blue Professional Stove Package", lines[0].En);
        Assert.Equal("暮蓝" + StoveRows.Professional.Title.Zh + "包裹", lines[0].Zh);
        Assert.Equal("Unpack Dusk Blue Professional Stove Package", lines[1].En);
        Assert.Equal("拆封 暮蓝" + StoveRows.Professional.Title.Zh + "包裹", lines[1].Zh);
    }

    [Fact]
    public void AColourPackageIsFoundFromItsId()
    {
        var ids = Dyes.Ids(StoveRows.Professional.Ids, Dyes.All[4]);

        Assert.Equal((StoveRows.Professional, Dyes.All[4]), Dyes.OfPackage(ids.Item, StoveRows.All));
        Assert.Null(Dyes.OfPackage(StoveRows.Professional.Ids.Item, StoveRows.All));
    }

    [Fact]
    public void UninstallTurnsAColourPackageIntoTheLargeStovePackageOfThatColour()
    {
        Assert.Equal(14422, Uninstall.StockItem(Dyes.Ids(StoveRows.Professional.Ids, Dyes.All[0]).Item, StoveRows.All));
        Assert.Equal(14429, Uninstall.StockItem(Dyes.Ids(StoveRows.Professional.Ids, Dyes.All[7]).Item, StoveRows.All));
    }

    [Fact]
    public void ADyeInTheMaterialsSettingIsRefused()
    {
        var (materials, problem) = MaterialList.Choose("20102:2, 20366:1", StoveRows.Professional, _ => true, _ => null, Array.Empty<(StoveKind, IReadOnlyList<int>, bool)>());

        Assert.NotNull(problem);
        Assert.Equal(MaterialList.Standard(StoveRows.Professional.Defaults.Materials), materials);
    }

    [Fact]
    public void TheDefaultMaterialsHoldNoDye()
    {
        foreach (var kind in StoveRows.All) Assert.DoesNotContain(MaterialList.Standard(kind.Defaults.Materials), Dyes.IsDye);
    }

    // The coloured icon is the plain one put through the dye shader: the painted panels take the dye, and the rest of
    // the picture, and every pixel's transparency, stays as it was.
    [Fact]
    public void AColourIconRecoloursOnlyThePaintedPanels()
    {
        var kind = StoveRows.Professional;
        var plain = Png.Decode(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "assets", kind.IconFile)));
        var marks = Png.Decode(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "assets", kind.IconMaskFile)));
        var mask = marks.Rgba;
        var blue = Paint.DyedIcons(plain, marks, new[] { Dyes.All[3].Colour }).Single();
        int changed = 0, painted = 0;

        for (var p = 0; p < plain.Width * plain.Height; p++)
        {
            Assert.Equal(plain.Rgba[p * 4 + 3], blue.Rgba[p * 4 + 3]);

            if (mask[p * 4] == 0)
            {
                Assert.Equal((plain.Rgba[p * 4], plain.Rgba[p * 4 + 1], plain.Rgba[p * 4 + 2]), (blue.Rgba[p * 4], blue.Rgba[p * 4 + 1], blue.Rgba[p * 4 + 2]));

                continue;
            }

            if (mask[p * 4] < 200 || plain.Rgba[p * 4 + 3] == 0) continue;

            painted++;

            // Dusk Blue has more blue than red.
            if (blue.Rgba[p * 4 + 2] > blue.Rgba[p * 4]) changed++;
        }

        Assert.True(painted > 1000, $"only {painted} dyed pixels in the icon");
        Assert.True(changed > painted * 9 / 10, $"{changed} of {painted} dyed pixels turned blue");
    }

    [Fact]
    public void AnEncodedPictureDecodesToTheSamePixels()
    {
        var picture = new Picture(3, 2, Enumerable.Range(0, 24).Select(i => (byte)(i * 10)).ToArray());

        var back = Png.Decode(Png.Encode(picture));

        Assert.Equal((3, 2), (back.Width, back.Height));
        Assert.Equal(picture.Rgba, back.Rgba);
    }
}
