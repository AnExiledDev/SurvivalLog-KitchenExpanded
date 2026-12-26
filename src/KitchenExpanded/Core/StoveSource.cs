using System;

namespace KitchenExpanded.Core;

/// <summary>What a stove cooks on right now, or why it can't cook.</summary>
public enum Source
{
    Electric,
    Fuel,
    PausedNoPower,
    PausedNoFuel,
}

/// <summary>
/// Picks what a stove cooks on. It runs on the base's power whenever the power is on. With the power out it burns fuel
/// only when its fuel backup is on and there is fuel in it.
/// </summary>
public static class StoveSource
{
    public static Source Choose(bool isPowerOff, bool isBackupOn, bool hasFuel)
    {
        if (!isPowerOff) return Source.Electric;

        if (!isBackupOn) return Source.PausedNoPower;

        return hasFuel ? Source.Fuel : Source.PausedNoFuel;
    }

    public static bool Cooks(Source source) => source is Source.Electric or Source.Fuel;

    /// <summary>
    /// The fuel the game should count as already burned when a cook moves onto fuel part way through. The game burns
    /// fuel as progress times cook time times rate, less what it has counted so far, and takes it from the first slot
    /// (<c>CookingComponent::UpdateFuelFromProgress</c>). Counting the cook so far as burned, less what is left of the
    /// slot being burned, makes the first slot burn on from where it was, so nothing burns for the time spent on power.
    /// Starting a cook does the same at progress 0 (<c>CookingComponent::StartCooking</c>).
    /// </summary>
    /// <param name="progress">How far the cook is, 0 to 1. Above 1 counts as 1, as the game does.</param>
    /// <param name="duration">The cook time in game seconds.</param>
    /// <param name="rate">The fuel rate after any talent that saves fuel.</param>
    /// <param name="burnValue">How much the first fuel slot burns for, or 0 when there is none.</param>
    /// <param name="burnProgress">How much of the first slot is already burned, 0 to 1.</param>
    public static float BurnedSoFar(float progress, float duration, float rate, int burnValue, float burnProgress) =>
        Math.Min(1f, progress) * duration * rate - burnValue * burnProgress;
}
