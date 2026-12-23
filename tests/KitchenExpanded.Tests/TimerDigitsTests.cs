using KitchenExpanded.Core;
using Xunit;

namespace KitchenExpanded.Tests;

public class TimerDigitsTests
{
    private const int Colon = 10;

    private static int[] Shown(int minutes) => Enumerable.Range(0, TimerDigits.Places).Select(place => TimerDigits.Cell(minutes, place)).ToArray();

    [Fact]
    public void TheTimerShowsHoursAndMinutes()
    {
        Assert.Equal(new[] { 0, 0, Colon, 0, 0 }, Shown(0));
        Assert.Equal(new[] { 0, 1, Colon, 3, 5 }, Shown(95));
        Assert.Equal(new[] { 1, 2, Colon, 0, 9 }, Shown(12 * 60 + 9));
    }

    [Fact]
    public void ATimeTheTimerCannotShowStopsAtItsEnds()
    {
        Assert.Equal(new[] { 9, 9, Colon, 5, 9 }, Shown(1_000_000));
        Assert.Equal(Shown(0), Shown(-5));
    }
}
