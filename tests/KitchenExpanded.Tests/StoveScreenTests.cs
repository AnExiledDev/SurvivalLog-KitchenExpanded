using System.Text.Json;
using KitchenExpanded.Core;
using Xunit;

namespace KitchenExpanded.Tests;

public class StoveScreenTests
{
    private static JsonElement Read(StoveScreen screen, bool isChinese = false) => JsonDocument.Parse(screen.Json(isChinese)).RootElement;

    // JavaScript numbers lose digits past 2^53, and the page sends the id back with the switch.
    [Fact]
    public void TheIdGoesAsTextSoABigOneStaysExact()
    {
        var page = Read(new StoveScreen(9007199254740993, false, Source.Electric, false));

        Assert.Equal("9007199254740993", page.GetProperty("id").GetString());
    }

    [Fact]
    public void ThePageGetsTheSwitchAndWhetherTheFirstFuelCanComeOut()
    {
        var page = Read(new StoveScreen(5, true, Source.Fuel, true));

        Assert.True(page.GetProperty("on").GetBoolean());
        Assert.True(page.GetProperty("take").GetBoolean());
    }

    // The status line turns red only when the stove can't cook.
    [Theory]
    [InlineData(Source.Electric, false)]
    [InlineData(Source.Fuel, false)]
    [InlineData(Source.PausedNoPower, true)]
    [InlineData(Source.PausedNoFuel, true)]
    public void TheStatusIsAProblemOnlyWhenItCannotCook(Source source, bool isProblem)
    {
        Assert.Equal(isProblem, Read(new StoveScreen(5, false, source, false)).GetProperty("problem").GetBoolean());
    }

    // The page colours the line orange while the stove burns fuel.
    [Theory]
    [InlineData(Source.Electric, false)]
    [InlineData(Source.Fuel, true)]
    [InlineData(Source.PausedNoPower, false)]
    [InlineData(Source.PausedNoFuel, false)]
    public void ThePageKnowsWhenItRunsOnFuel(Source source, bool isFuel)
    {
        Assert.Equal(isFuel, Read(new StoveScreen(5, true, source, false)).GetProperty("fuel").GetBoolean());
    }

    // Each state says something different, so the player can tell what the stove runs on and why it stopped.
    [Fact]
    public void EveryStateHasItsOwnLine()
    {
        var lines = new[] { Source.Electric, Source.Fuel, Source.PausedNoPower, Source.PausedNoFuel }.Select(source => StoveScreen.Status(source).En).ToArray();

        Assert.Equal(lines.Length, lines.Distinct().Count());
    }

    [Fact]
    public void TheScreenFollowsTheGamesLanguage()
    {
        var screen = new StoveScreen(5, false, Source.PausedNoPower, false);

        Assert.Equal(Texts.Screen.NoPower.En, Read(screen).GetProperty("status").GetString());
        Assert.Equal(Texts.Screen.NoPower.Zh, Read(screen, isChinese: true).GetProperty("status").GetString());
        Assert.Equal(Texts.Screen.BackupLabel.Zh, Read(screen, isChinese: true).GetProperty("label").GetString());
    }

    // The page reads the JSON as plain ASCII, so Chinese goes escaped and still parses back to the same text.
    [Fact]
    public void TheJsonIsPlainAscii()
    {
        var json = new StoveScreen(5, true, Source.Fuel, true).Json(isChinese: true);

        Assert.All(json, c => Assert.InRange(c, ' ', '~'));
    }
}
