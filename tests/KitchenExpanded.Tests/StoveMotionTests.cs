using KitchenExpanded.Core;
using Xunit;

namespace KitchenExpanded.Tests;

// What moves on the stove has to match what the stove is doing in the game.
public class StoveMotionTests
{
    private static void Run(StoveMotion motion, float seconds)
    {
        for (var t = 0f; t < seconds; t += 0.05f) motion.Step(0.05f);
    }

    private static StoveMotion Cooking(int dishes)
    {
        var motion = new StoveMotion();

        motion.Cook();
        motion.Dishes = dishes;
        Run(motion, 5f);

        return motion;
    }

    [Fact]
    public void ANewStoveIsColdAndStill()
    {
        var motion = new StoveMotion();

        Assert.False(motion.Step(0.05f));
        Assert.Equal((0f, 0f, 0f, 0f), (motion.Glow, motion.FanSpeed, motion.Beacon, motion.Timer));
        Assert.False(motion.ShowsFood(0));
    }

    [Fact]
    public void OneDishHeatsOnlyItsOwnSide()
    {
        var motion = Cooking(dishes: 1);

        Assert.True(motion.Heat(0) > 0.9f);
        Assert.Equal(0f, motion.Heat(1));
        Assert.True(motion.ShowsFood(0));
        Assert.False(motion.ShowsFood(1));
    }

    [Fact]
    public void TwoDishesHeatBothSidesAndTurnTheFanFaster()
    {
        var one = Cooking(dishes: 1);
        var two = Cooking(dishes: 2);

        Assert.True(two.Heat(1) > 0.9f);
        Assert.True(two.FanSpeed > one.FanSpeed && one.FanSpeed > 0f);
    }

    [Fact]
    public void EverythingStopsWhenCookingStops()
    {
        var motion = Cooking(dishes: 2);

        motion.Stop();
        Run(motion, 15f);

        Assert.Equal((0f, 0f, 0f), (motion.Heat(0), motion.Heat(1), motion.FanSpeed));
        Assert.Equal((0f, 0f, 0f, 0f, 0f), (motion.OvenLamp, motion.Element, motion.HoodLamp, motion.Beacon, motion.Timer));
        Assert.Equal((0f, 0f, 0f), motion.Lid(0));
        Assert.False(motion.ShowsFood(0));
        Assert.False(motion.Step(0.05f));
    }

    [Fact]
    public void FinishedFoodWaitsWithABlinkingLightUntilItIsTaken()
    {
        var motion = Cooking(dishes: 2);

        motion.FoodReady();
        Run(motion, 15f);

        var lights = new List<float>();

        for (var i = 0; i < 60; i++)
        {
            Assert.True(motion.Step(0.05f));
            lights.Add(motion.Beacon);
        }

        Assert.True(lights.Max() - lights.Min() > 1f);
        Assert.Equal(0f, motion.Glow);
        Assert.True(motion.ShowsFood(0) && motion.ShowsFood(1));

        motion.FoodTaken();
        motion.Step(0.05f);

        Assert.False(motion.ShowsFood(0) || motion.ShowsFood(1));
        Assert.Equal(0f, motion.Beacon);
        Assert.False(motion.Step(0.05f));
    }

    // The next pot can hold another number of dishes, so the old count must not carry over.
    [Fact]
    public void ANewPotCountsItsDishesAgain()
    {
        var motion = Cooking(dishes: 2);

        motion.FoodReady();
        motion.FoodTaken();
        motion.Cook();

        Assert.Equal(0, motion.Dishes);
        Assert.False(motion.IsOn(1));
    }

    [Fact]
    public void TheTimerCountsDownInMinutes()
    {
        var motion = new StoveMotion();

        motion.SetProgress(7200f, 1500f);
        Assert.Equal(95, motion.MinutesLeft);

        motion.SetProgress(7200f, 7300f);
        Assert.Equal(0, motion.MinutesLeft);
    }

    [Fact]
    public void AStoveThatLeavesTheWorldGoesColdAtOnce()
    {
        var motion = Cooking(dishes: 2);

        motion.Reset();

        Assert.Equal((0f, 0f), (motion.Glow, motion.FanSpeed));
        Assert.False(motion.IsCooking || motion.IsReady);

        // One more frame puts the parts out, then it rests.
        Assert.True(motion.Step(0.05f));
        Assert.False(motion.Step(0.05f));
    }
}
