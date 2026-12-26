using KitchenExpanded.Core;
using Xunit;

namespace KitchenExpanded.Tests;

public class BackupSwitchesTests
{
    [Fact]
    public void EveryStoveStartsWithItsBackupOff()
    {
        Assert.False(new BackupSwitches().IsOn(42));
    }

    // Each stove has its own switch: turning one on leaves the others alone.
    [Fact]
    public void TheSwitchBelongsToOneStove()
    {
        var switches = new BackupSwitches();

        switches.Set(1, true);

        Assert.True(switches.IsOn(1));
        Assert.False(switches.IsOn(2));

        switches.Set(1, false);

        Assert.False(switches.IsOn(1));
    }

    // The game gives a loaded stove its id only after it has read the save, so the switch waits for that id and then
    // lands on that stove and no other.
    [Fact]
    public void ALoadedSwitchFollowsTheIdTheStoveGetsLater()
    {
        var switches = new BackupSwitches();
        long newId = 0;

        switches.Loaded(() => newId);

        Assert.False(switches.IsOn(7));

        newId = 7;

        Assert.True(switches.IsOn(7));
        Assert.False(switches.IsOn(8));
    }

    // A switch the player turns off after the load stays off, even though the load said on.
    [Fact]
    public void TurningALoadedSwitchOffSticks()
    {
        var switches = new BackupSwitches();

        switches.Loaded(() => 7);
        switches.Set(7, false);

        Assert.False(switches.IsOn(7));
    }

    // A new load gives every stove a new id, so nothing from the last save may carry over onto another stove.
    [Fact]
    public void ClearingForgetsEverySwitch()
    {
        var switches = new BackupSwitches();
        long newId = 0;

        switches.Set(3, true);
        switches.Loaded(() => newId);
        switches.Clear();
        newId = 9;

        Assert.False(switches.IsOn(3));
        Assert.False(switches.IsOn(9));
    }
}
