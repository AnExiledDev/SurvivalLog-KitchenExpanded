using KitchenExpanded.Core;
using Xunit;

namespace KitchenExpanded.Tests;

public class StoveSourceTests
{
    // With the power on the stove always cooks on electricity. The backup and the fuel in it change nothing then, so no
    // fuel burns while there is power.
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void WithThePowerOnItRunsOnElectricity(bool isBackupOn, bool hasFuel)
    {
        Assert.Equal(Source.Electric, StoveSource.Choose(isPowerOff: false, isBackupOn, hasFuel));
    }

    // With the backup off it acts like the game's electric cookers: no power, no cooking, fuel or not.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WithTheBackupOffAnOutageStopsIt(bool hasFuel)
    {
        Assert.Equal(Source.PausedNoPower, StoveSource.Choose(isPowerOff: true, isBackupOn: false, hasFuel));
    }

    [Fact]
    public void WithTheBackupOnAnOutageBurnsTheFuel()
    {
        Assert.Equal(Source.Fuel, StoveSource.Choose(isPowerOff: true, isBackupOn: true, hasFuel: true));
    }

    [Fact]
    public void WithTheBackupOnButNoFuelItWaits()
    {
        Assert.Equal(Source.PausedNoFuel, StoveSource.Choose(isPowerOff: true, isBackupOn: true, hasFuel: false));
    }

    [Theory]
    [InlineData(Source.Electric, true)]
    [InlineData(Source.Fuel, true)]
    [InlineData(Source.PausedNoPower, false)]
    [InlineData(Source.PausedNoFuel, false)]
    public void OnlyElectricityAndFuelCook(Source source, bool cooks)
    {
        Assert.Equal(cooks, StoveSource.Cooks(source));
    }

    // The game burns progress x cook time x rate, less what it counted so far. A cook that moves onto fuel half way
    // through must burn only for the half still to go, so the half spent on power is counted as burned already.
    [Fact]
    public void SwitchingToFuelMidCookBurnsOnlyForTheTimeLeft()
    {
        const float duration = 3600f;
        const float rate = 0.5f;
        var counted = StoveSource.BurnedSoFar(progress: 0.5f, duration, rate, burnValue: 0, burnProgress: 0f);

        var burnedByTheEnd = 1f * duration * rate - counted;

        Assert.Equal(900f, burnedByTheEnd, 3);
    }

    // The first slot may be part burned from an earlier outage. It carries on from there instead of starting fresh.
    [Fact]
    public void APartBurnedFirstSlotCarriesOnWhereItStopped()
    {
        var counted = StoveSource.BurnedSoFar(progress: 0.25f, duration: 1000f, rate: 1f, burnValue: 100, burnProgress: 0.4f);

        Assert.Equal(250f - 40f, counted, 3);
    }

    // Starting on fuel at progress 0 must match what the game does when a fuel stove starts a cook.
    [Fact]
    public void AtTheStartItMatchesAFreshFuelCook()
    {
        Assert.Equal(-60f, StoveSource.BurnedSoFar(progress: 0f, duration: 500f, rate: 1f, burnValue: 200, burnProgress: 0.3f), 3);
    }

    // The game stops counting at a finished cook, so progress past 1 must not count extra fuel as burned.
    [Fact]
    public void ProgressPastTheEndCountsAsTheEnd()
    {
        Assert.Equal(StoveSource.BurnedSoFar(1f, 100f, 2f, 0, 0f), StoveSource.BurnedSoFar(1.3f, 100f, 2f, 0, 0f));
    }
}
