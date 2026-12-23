using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace KitchenExpanded.Core;

/// <summary>What one dish uses on the stove: its flames, its oven, its lid and its food, by their names in the model.</summary>
public sealed record DishParts(string[] Flames, string Oven, string Lid, string[] Food);

/// <summary>The parts of the stove's model that move or light up, by their names in the model file.</summary>
public static class StoveParts
{
    public const string Fan = "Fan";

    public static readonly IReadOnlyList<DishParts> Dishes = new DishParts[]
    {
        new(new[] { "Flame_stock", "Flame_pan" }, "OvenL", "LidStock", new[] { "FoodPan", "FoodOvenL" }),
        new(new[] { "Flame_pot", "Flame_sauce", "Flame_fry" }, "OvenR", "LidPot", new[] { "FoodSauce", "FoodFry", "FoodGriddle", "FoodOvenR" }),
    };

    /// <summary>The timer's places, left to right.</summary>
    public static readonly IReadOnlyList<string> Digits = Enumerable.Range(0, TimerDigits.Places).Select(place => "Digit" + place).ToArray();

    // The model file's materials.
    public const string Painted = "Painted", Glass = "Glass", Flame = "Flame", Element = "Element", OvenLamp = "OvenLamp", HoodLamp = "HoodLamp", Beacon = "Beacon", Digit = "Digits";

    /// <summary>Every part the model file keeps apart from the body, with an axis for the reader (they all stand upright).</summary>
    public static readonly IReadOnlyDictionary<string, Vector3> Movers = Dishes
        .SelectMany(dish => dish.Flames.Concat(dish.Food).Append(dish.Oven).Append(dish.Lid))
        .Concat(Digits).Append(Fan)
        .ToDictionary(name => name, _ => Vector3.UnitY);
}
