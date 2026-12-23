using System;

namespace KitchenExpanded.Core;

/// <summary>
/// How one stove moves. The game says what the stove is doing (<see cref="Cook"/>, <see cref="Stop"/>,
/// <see cref="FoodReady"/>, <see cref="FoodTaken"/>) and <see cref="Step"/> moves every part towards that. The first dish
/// has two burners and the left oven, the second three burners and the right oven.
/// </summary>
public sealed class StoveMotion
{
    public const int DishCount = 2;

    private const float OneDishFan = 10f;
    private const float TwoDishFan = 15f;

    private readonly float[] _heat = new float[DishCount];
    private float _time;
    private bool _wasStill = true;

    public bool IsCooking { get; private set; }

    public bool IsReady { get; private set; }

    /// <summary>How many dishes the pot is making, or 0 when nobody has looked yet.</summary>
    public int Dishes { get; set; }

    /// <summary>What the timer shows, in minutes of game time.</summary>
    public int MinutesLeft { get; private set; }

    /// <summary>How far the hood fan has turned, in degrees.</summary>
    public float FanAngle { get; private set; }

    /// <summary>The hood fan's speed, in radians a second.</summary>
    public float FanSpeed { get; private set; }

    public void Cook()
    {
        // A new pot can hold a different number of dishes.
        if (!IsCooking) Dishes = 0;

        IsCooking = true;
        IsReady = false;
    }

    public void Stop() => IsCooking = false;

    public void FoodReady()
    {
        IsCooking = false;
        IsReady = true;
    }

    public void FoodTaken() => IsReady = false;

    /// <summary>Everything off at once, for a stove that leaves the world.</summary>
    public void Reset()
    {
        IsCooking = IsReady = false;
        Dishes = MinutesLeft = 0;
        FanSpeed = 0f;
        Array.Clear(_heat, 0, _heat.Length);
        _wasStill = false;
    }

    /// <summary>Sets the timer from the game's cooking progress, both in game seconds, the way the bar over the stove counts.</summary>
    public void SetProgress(float total, float elapsed) => MinutesLeft = (int)Math.Max(0f, total - elapsed) / 60;

    /// <summary>Whether this dish is on the stove and cooking.</summary>
    public bool IsOn(int dish) => IsCooking && (dish == 0 || Dishes > dish);

    /// <summary>The food shows while it cooks and until it is taken.</summary>
    public bool ShowsFood(int dish) => IsOn(dish) || IsReady && (dish == 0 || Dishes > dish);

    /// <summary>How hot a dish's burners are, from 0 to 1.</summary>
    public float Heat(int dish) => _heat[dish] < 0.004f ? 0f : _heat[dish];

    /// <summary>The hottest dish. Both ovens and the hood share their glow, so it follows this.</summary>
    public float Glow => Math.Max(Heat(0), Heat(1));

    /// <summary>Moves the stove on. Returns false when nothing changed, so there is nothing to draw.</summary>
    public bool Step(float seconds)
    {
        var isStill = !IsCooking && !IsReady && Glow <= 0f && FanSpeed <= 0f;

        // The first still frame is drawn too, so the last flame goes out.
        if (isStill && _wasStill) return false;

        _wasStill = isStill;
        _time += seconds;

        for (var dish = 0; dish < DishCount; dish++) _heat[dish] = IsOn(dish) ? Ease(_heat[dish], 1f, 3f, seconds) : Ease(_heat[dish], 0f, 7f, seconds);

        var fan = !IsCooking ? 0f : IsOn(1) ? TwoDishFan : OneDishFan;

        FanSpeed = Ease(FanSpeed, fan, IsCooking ? 1.2f : 0.8f, seconds);

        if (!IsCooking && FanSpeed < 0.05f) FanSpeed = 0f;

        FanAngle = (FanAngle + FanSpeed * seconds * 180f / MathF.PI) % 360f;

        return true;
    }

    /// <summary>A flame's size sideways and upwards, and its turn in degrees. <paramref name="flame"/> counts within its dish.</summary>
    public (float Wide, float High, float Turn) Flame(int dish, int flame)
    {
        var heat = Heat(dish);
        var flicker = 1f + 0.16f * MathF.Sin(_time * 23f + flame * 2.1f) + 0.1f * MathF.Sin(_time * 41f + flame * 5.3f);

        return (0.8f + 0.2f * heat, Math.Max(0.01f, heat * flicker), Degrees(0.05f * MathF.Sin(_time * 9f + flame)));
    }

    /// <summary>A dish's pan lid: how far it lifts, and its tilt in degrees. It jumps in short bursts, the way a boiling pot does.</summary>
    public (float Lift, float TiltX, float TiltZ) Lid(int dish)
    {
        var wave = Math.Max(0f, MathF.Sin(_time * 2.3f + dish * 1.9f));
        var burst = wave * wave * Heat(dish);
        var shake = MathF.Sin(_time * 47f) * burst;

        return (Math.Abs(shake) * 0.011f, Degrees(shake * 0.035f), Degrees(MathF.Sin(_time * 39f + 1f) * burst * 0.045f));
    }

    public float OvenLamp => 1.5f * Glow;

    public float Element => Glow * (1.05f + 0.12f * MathF.Sin(_time * 3f));

    public float HoodLamp => 1.8f * Glow;

    /// <summary>The light on the hood: steady while cooking, blinking when the food is ready.</summary>
    public float Beacon => IsReady ? 0.5f + 2f * Blink : IsCooking ? 0.9f : 0f;

    public float Timer => IsReady ? 0.4f + 1.6f * Blink : IsCooking ? 1.8f : 0f;

    private float Blink => 0.5f + 0.5f * MathF.Sin(_time * 4f);

    private static float Ease(float from, float to, float rate, float seconds) => from + (to - from) * (1f - MathF.Exp(-rate * seconds));

    private static float Degrees(float radians) => radians * 180f / MathF.PI;
}
