using KitchenExpanded.Core;
using Xunit;

namespace KitchenExpanded.Tests;

public class CookingTests
{
    // The game allows several dishes from Cooking 3. Below it, ours makes as many as its setting says.
    [Theory]
    [InlineData(4, 1, 2, 2)]
    [InlineData(1, 1, 2, 1)]
    [InlineData(4, 2, 3, 3)]
    [InlineData(4, 3, 2, 4)]
    [InlineData(4, 5, 1, 4)]
    [InlineData(4, 1, 0, 1)]
    [InlineData(0, 1, 2, 0)]
    public void DishesFollowTheCookingLevelAndTheSetting(int matched, int level, int below, int made)
    {
        Assert.Equal(made, Cooking.Dishes(matched, level, unlockLevel: 3, below));
    }

    [Fact]
    public void DishesSideBySideTakeAsLongAsTheSlowest()
    {
        Assert.Equal(40f, Cooking.SideBySide(new[] { 30, 60, 45 }, 1.5f));
    }

    // One dish is the game's sum already, and a speed of 0 would divide by nothing.
    [Fact]
    public void OneDishOrNoSpeedKeepsTheGamesTime()
    {
        Assert.Null(Cooking.SideBySide(new[] { 60 }, 1.5f));
        Assert.Null(Cooking.SideBySide(new int[0], 1.5f));
        Assert.Null(Cooking.SideBySide(new[] { 30, 60 }, 0f));
    }
}
