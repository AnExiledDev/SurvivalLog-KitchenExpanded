using KitchenExpanded.Core;
using Xunit;

namespace KitchenExpanded.Tests;

// A game without the mod drops what it does not know, so Uninstall prep must turn every stove id into the Large Stove's
// and leave everything else alone (the game's stoves most of all).
public class UninstallTests
{
    [Fact]
    public void EachStoveBecomesALargeGasStove()
    {
        Assert.All(StoveRows.All, kind =>
        {
            Assert.Equal(55000, Uninstall.StockFurniture(kind.Ids.Furniture, StoveRows.All));
            Assert.Equal(14051, Uninstall.StockItem(kind.Ids.Item, StoveRows.All));
        });
    }

    [Theory]
    [InlineData(55001)]
    [InlineData(55000)]
    [InlineData(14051)]
    [InlineData(0)]
    public void AnythingElseIsLeftAlone(int id)
    {
        Assert.Null(Uninstall.StockItem(id, StoveRows.All));
        Assert.Null(Uninstall.StockFurniture(id, StoveRows.All));
    }

    [Fact]
    public void ThePlainRecipeAndEveryColorsRecipeAreTakenOff()
    {
        Assert.Equal(new[] { 98001, 980011, 980012, 980013, 980014, 980015, 980016, 980017, 980018 }, Uninstall.RecipesOf(StoveRows.All));
    }

    [Fact]
    public void BoughtStovesAreRecordedAsLargeGasStoves()
    {
        var ours = StoveRows.Professional.Ids.Furniture;
        var records = new Dictionary<int, int> { [55000] = 4, [ours] = 2, [55001] = 1 };

        Assert.Equal(new[] { (ours, 55000, 2) }, Uninstall.LedgerMoves(records, StoveRows.All));
        Assert.Empty(Uninstall.LedgerMoves(new Dictionary<int, int> { [ours] = 0 }, StoveRows.All));
    }
}
