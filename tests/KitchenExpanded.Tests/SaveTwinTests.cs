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

    // The switch is the player's choice for that stove, so it has to come back on the stove it was saved with.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheFuelBackupSwitchSurvivesASaveAndLoad(bool isBackupOn)
    {
        var save = Placed(StoveRows.Professional);

        save.IsBackupOn = isBackupOn;
        SaveTwin.ToStock(ref save, Kinds);
        save.IsBackupOn = !isBackupOn;

        Assert.True(SaveTwin.FromStock(ref save, Kinds));
        Assert.Equal(isBackupOn, save.IsBackupOn);
    }

    // The save loads as a Large Stove without the mod, and a Large Stove burns fuel, so its pot has to say so too.
    [Fact]
    public void ACookingStoveIsSavedBurningFuelAndLoadsOnPower()
    {
        var save = Placed(StoveRows.Professional);

        save.CookingType = StoveRows.Electric;
        SaveTwin.ToStock(ref save, Kinds);

        Assert.Equal(StoveRows.BurnsFuel, save.CookingType);

        SaveTwin.FromStock(ref save, Kinds);

        Assert.Equal(StoveRows.Electric, save.CookingType);
    }

    // Saves from 0.1.x have the marker with no backup letter and a pot that burned fuel. They load electric, backup off.
    [Fact]
    public void AnOlderSaveLoadsElectricWithItsBackupOff()
    {
        var kind = StoveRows.Professional;
        var save = new SaveTwin.Fields { AgentConfigId = 55000, Name = kind.SaveMarker + "a", CookingType = StoveRows.BurnsFuel };

        Assert.True(SaveTwin.FromStock(ref save, Kinds));
        Assert.Equal((kind.Ids.Furniture, StoveRows.Electric, false), (save.AgentConfigId, save.CookingType, save.IsBackupOn));
    }

    // A stove that never cooked has cook type 0, which must stay 0 both ways.
    [Fact]
    public void AStoveThatNeverCookedKeepsNoCookType()
    {
        var save = Placed(StoveRows.Professional);

        SaveTwin.ToStock(ref save, Kinds);
        SaveTwin.FromStock(ref save, Kinds);

        Assert.Equal(0, save.CookingType);
    }

    // Uninstall prep saves each stove with its backup off. What is left is a Large Stove whose pot burns fuel, and a
    // marker with no backup letter, which the game without the mod only shows as a name.
    [Fact]
    public void UninstallPrepLeavesAPlainLargeStove()
    {
        var kind = StoveRows.Professional;
        var save = Placed(kind);

        save.CookingType = StoveRows.Electric;
        save.IsBackupOn = false;
        SaveTwin.ToStock(ref save, Kinds);

        Assert.Equal((kind.Stock.Furniture, StoveRows.BurnsFuel, kind.SaveMarker + "a"), (save.AgentConfigId, save.CookingType, save.Name));
    }

    // A packed stove has no pot and no switch. Only a placed stove carries the backup letter.
    [Fact]
    public void APackedStoveCarriesNoBackup()
    {
        var kind = StoveRows.Professional;
        var save = new SaveTwin.Fields { AgentConfigId = 7, IsBagFurniture = true, BagFurnitureConfigId = kind.Ids.Furniture, IsBackupOn = true };

        SaveTwin.ToStock(ref save, Kinds);

        Assert.Equal(kind.SaveMarker + "b", save.Name);
    }

    // The save hook skips a save on the ids alone, so every stove must still be found, standing or packed.
    [Fact]
    public void TheIdCheckFindsEveryStoveStandingOrPacked()
    {
        foreach (var kind in Kinds)
        {
            Assert.True(StoveRows.HasStove(kind.Ids.Furniture, false, 0));
            Assert.True(StoveRows.HasStove(7, true, kind.Ids.Furniture));
        }
    }

    // Whatever the id check skips must be something the swap would have left alone anyway.
    [Fact]
    public void WhatTheIdCheckSkipsTheSwapLeavesAlone()
    {
        var ids = new List<int> { 0, 7, StoveRows.LargeGas.Furniture };

        foreach (var kind in Kinds) ids.AddRange(new[] { kind.Ids.Furniture, kind.Stock.Furniture, kind.Ids.Item, kind.Ids.Cook });

        foreach (var agent in ids)
            foreach (var isBag in new[] { false, true })
                foreach (var bag in ids)
                {
                    if (StoveRows.HasStove(agent, isBag, bag)) continue;

                    var save = new SaveTwin.Fields { AgentConfigId = agent, IsBagFurniture = isBag, BagFurnitureConfigId = bag };

                    Assert.False(SaveTwin.ToStock(ref save, Kinds));
                }
    }

    // A stove id sitting in the packed field of a save that is not packed is not a stove.
    [Fact]
    public void APackedIdOnAnUnpackedSaveIsNotAStove()
    {
        Assert.False(StoveRows.HasStove(StoveRows.LargeGas.Furniture, false, StoveRows.Professional.Ids.Furniture));
    }
}
