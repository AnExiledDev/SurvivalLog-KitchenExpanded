using KitchenExpanded.Core;
using Xunit;

namespace KitchenExpanded.Tests;

/// <summary>
/// The stoves' materials and returns are settled once for the table rows and the Mod Manager's questions alike, so
/// what the Mods screen says about a list is what the game then does with it.
/// </summary>
public class StoveChoicesTests
{
    private const string Section = "ProfessionalStove";
    private const string HalfOfTheDefault = "20004:3,20360:2,20104:1,20210:1,20361:1";

    private static IReadOnlyList<StoveChoice> Choices(Func<StoveSettings, StoveSettings>? change = null) =>
        StoveChoices.Of(StoveRows.All.Select(kind => change == null ? kind.Defaults : change(kind.Defaults)).ToList(), id => id != 99999, _ => null);

    [Fact]
    public void WithTheDefaultsTheListsCanBeUsedAndABlankReturnsGivesBackHalf()
    {
        var choices = Choices();

        Assert.Equal("", StoveChoices.Problem(choices, Section, "Materials", false));
        Assert.Equal("", StoveChoices.Problem(choices, Section, "Returns", false));
        Assert.Equal(HalfOfTheDefault, StoveChoices.Blank(choices, Section, "Returns"));
        Assert.Equal(MaterialList.Standard(HalfOfTheDefault), choices[0].Back);
        Assert.Equal("Follows Return percent: 50% of the materials.", StoveChoices.BlankNote(choices, Section, "Returns", false));
        Assert.Equal("按「Return percent」返还材料的 50%。", StoveChoices.BlankNote(choices, Section, "Returns", true));
    }

    [Fact]
    public void TheBlankReturnsFollowsTheReturnPercent()
    {
        var choices = Choices(settings => settings with { ReturnPercent = 100 });

        Assert.Equal("20004:6,20360:3,20104:3,20210:2,20361:2", StoveChoices.Blank(choices, Section, "Returns"));
        Assert.StartsWith("Follows Return percent: 100%", StoveChoices.BlankNote(choices, Section, "Returns", false));
    }

    [Fact]
    public void ABlankReturnsFollowsThePlayersMaterials()
    {
        var choices = Choices(settings => settings with { Materials = "20312:4" });

        Assert.Equal("20312:2", StoveChoices.Blank(choices, Section, "Returns"));
        Assert.Equal(new[] { 20312, 20312 }, choices[0].Back);
    }

    // The stove is made of its default when the player's list fails, so that is what a blank Returns halves.
    [Fact]
    public void ABlankReturnsFollowsTheDefaultWhenThePlayersMaterialsFail()
    {
        var choices = Choices(settings => settings with { Materials = "99999:2" });

        Assert.Equal(HalfOfTheDefault, StoveChoices.Blank(choices, Section, "Returns"));
        Assert.StartsWith("The game has no item 99999,", StoveChoices.Problem(choices, Section, "Materials", false));
        Assert.StartsWith("游戏里没有物品 99999", StoveChoices.Problem(choices, Section, "Materials", true));
    }

    [Fact]
    public void AReturnsListSetByHandIsWhatComesBack()
    {
        var listed = Choices(settings => settings with { Returns = "20312:2" });

        Assert.Equal(new[] { 20312, 20312 }, listed[0].Back);
        Assert.Equal("", StoveChoices.Problem(listed, Section, "Returns", false));
        Assert.Equal(HalfOfTheDefault, StoveChoices.Blank(listed, Section, "Returns"));
        Assert.Empty(Choices(settings => settings with { Returns = "none" })[0].Back);
    }

    [Fact]
    public void AReturnsListTheGameCannotUseIsExplainedOnTheScreen()
    {
        var choices = Choices(settings => settings with { Returns = "99999:1" });

        Assert.StartsWith("The game has no item 99999, so taking the stove down gives back", StoveChoices.Problem(choices, Section, "Returns", false));
        Assert.Equal(MaterialList.Standard(HalfOfTheDefault), choices[0].Back);
    }

    [Fact]
    public void OtherSettingsGetNoAnswer()
    {
        var choices = Choices(settings => settings with { Materials = "" });

        Assert.Equal("", StoveChoices.Problem(choices, Section, "CookSpeed", false));
        Assert.Equal("", StoveChoices.Problem(choices, "Dismantle", "ReturnPercent", false));
        Assert.Equal("", StoveChoices.Blank(choices, Section, "Materials"));
        Assert.Equal("", StoveChoices.BlankNote(choices, Section, "Materials", false));
        Assert.NotEqual("", StoveChoices.Problem(choices, Section, "Materials", false));
    }
}
