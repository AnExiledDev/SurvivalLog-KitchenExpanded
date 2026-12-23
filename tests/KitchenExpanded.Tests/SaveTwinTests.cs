using KitchenExpanded.Core;
using Xunit;

namespace KitchenExpanded.Tests;

public class SaveTwinTests
{
    private static readonly IReadOnlyList<StoveKind> Kinds = StoveRows.All;

    private static SaveTwin.Fields Placed(StoveKind kind) => new() { AgentConfigId = kind.Ids.Furniture };

    // Without the mod the game must find an id it knows, or the save does not load.
    [Fact]
    public void APlacedStoveIsSavedAsALargeGasStoveAndComesBackAsItself()
    {
        var kind = StoveRows.Professional;
        var save = Placed(kind);

        Assert.True(SaveTwin.ToStock(ref save, Kinds));
        Assert.Equal(55000, save.AgentConfigId);
        Assert.StartsWith(SaveTwin.MarkerStart, save.Name);

        Assert.True(SaveTwin.FromStock(ref save, Kinds));
        Assert.Equal(kind.Ids.Furniture, save.AgentConfigId);
        Assert.Null(save.Name);
    }

    [Fact]
    public void APackedStoveSwapsItsPackedIdToo()
    {
        var kind = StoveRows.Professional;
        var save = new SaveTwin.Fields { AgentConfigId = 7, IsBagFurniture = true, BagFurnitureConfigId = kind.Ids.Furniture };

        SaveTwin.ToStock(ref save, Kinds);

        Assert.Equal((7, 55000), (save.AgentConfigId, save.BagFurnitureConfigId));

        SaveTwin.FromStock(ref save, Kinds);

        Assert.Equal((7, kind.Ids.Furniture), (save.AgentConfigId, save.BagFurnitureConfigId));
    }

    // A real Large Stove has no marker, so loading must never turn it into one of ours.
    [Fact]
    public void ARealLargeGasStoveStaysOne()
    {
        var save = new SaveTwin.Fields { AgentConfigId = 55000 };

        Assert.False(SaveTwin.ToStock(ref save, Kinds));
        Assert.False(SaveTwin.FromStock(ref save, Kinds));
        Assert.Equal(55000, save.AgentConfigId);
        Assert.Null(save.Name);
    }

    // Only the ids the marker names turn back: a marked packed id never changes the placed one.
    [Fact]
    public void OnlyTheIdsTheMarkerNamesAreTurnedBack()
    {
        var kind = StoveRows.Professional;
        var save = new SaveTwin.Fields { AgentConfigId = 55000, IsBagFurniture = true, BagFurnitureConfigId = 55000, Name = kind.SaveMarker + "b" };

        SaveTwin.FromStock(ref save, Kinds);

        Assert.Equal((55000, kind.Ids.Furniture), (save.AgentConfigId, save.BagFurnitureConfigId));

        save = new SaveTwin.Fields { AgentConfigId = 55000, IsBagFurniture = true, BagFurnitureConfigId = 55000, Name = kind.SaveMarker + "a" };

        SaveTwin.FromStock(ref save, Kinds);

        Assert.Equal((kind.Ids.Furniture, 55000), (save.AgentConfigId, save.BagFurnitureConfigId));
    }

    [Fact]
    public void ASaveThatAlreadyHasANameIsLeftAlone()
    {
        var save = Placed(StoveRows.Professional);

        save.Name = "Kitchen";

        Assert.False(SaveTwin.ToStock(ref save, Kinds));
        Assert.Equal((StoveRows.Professional.Ids.Furniture, "Kitchen"), (save.AgentConfigId, save.Name));
    }

    [Fact]
    public void OtherFurnitureIsNotTouched()
    {
        var save = new SaveTwin.Fields { AgentConfigId = 60009, Name = "Kitchen" };

        Assert.False(SaveTwin.FromStock(ref save, Kinds));

        save.Name = null;

        Assert.False(SaveTwin.ToStock(ref save, Kinds));
        Assert.Equal(60009, save.AgentConfigId);
        Assert.Null(save.Name);
    }

    // A stove whose rows could not be added has no furniture row, and a save holding its id would not load.
    [Fact]
    public void AStoveTheGameHasNoRowsForLoadsAsALargeGasStove()
    {
        var skipped = StoveRows.Professional;
        var save = Placed(skipped);

        SaveTwin.ToStock(ref save, Kinds);

        Assert.False(SaveTwin.FromStock(ref save, SaveTwin.Loadable(Kinds, new[] { skipped })));
        Assert.Equal(55000, save.AgentConfigId);
    }
}
