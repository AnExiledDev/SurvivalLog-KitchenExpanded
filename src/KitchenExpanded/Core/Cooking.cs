using System;
using System.Collections.Generic;
using System.Linq;

namespace KitchenExpanded.Core;

/// <summary>How many dishes one pot on our stove makes and how long it cooks.</summary>
public static class Cooking
{
    /// <summary>What the game cooks a recipe for when its row is missing (CalcBaseCookDuration).</summary>
    public const int MissingCookTime = 30;

    /// <summary>
    /// How many of the <paramref name="matched"/> dishes the pot makes: all of them from the Cooking level at which the
    /// game allows several on any stove, and up to <paramref name="below"/> before it.
    /// </summary>
    public static int Dishes(int matched, int level, int unlockLevel, int below) =>
        level >= unlockLevel ? matched : Math.Min(matched, Math.Max(1, below));

    /// <summary>
    /// How long a pot of several dishes cooks when they cook side by side: as long as the slowest one. The game adds
    /// them all up. Null when the game's time is already right: one dish, or a speed it cannot divide by.
    /// </summary>
    public static float? SideBySide(IReadOnlyCollection<int> cookTimes, float speed) =>
        cookTimes.Count < 2 || speed <= 0f ? null : cookTimes.Max() / speed;
}
