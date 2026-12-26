using System;
using KitchenExpanded.Adapters;

namespace KitchenExpanded;

/// <summary>
/// What other mods can ask about a stove. They find this class by its name, so they need no reference to this mod.
/// The stove's cook row says it runs on power, which is only half of it when its fuel backup is on.
/// Keep the names and the parameters as they are.
/// </summary>
public static class StoveBackup
{
    /// <summary>Whether this furniture is one of our stoves with its fuel backup on.</summary>
    public static bool IsOn(long furnitureId) => Ask(() => StovePower.HasBackupOn(furnitureId));

    /// <summary>Whether this furniture is one of our stoves and could cook right now, on power or on its backup fuel.</summary>
    public static bool CanCook(long furnitureId) => Ask(() => StovePower.CanCook(furnitureId));

    // Another mod is asking, so a failure here must not break it.
    private static bool Ask(Func<bool> question)
    {
        try
        {
            return question();
        }
        catch (Exception)
        {
            return false;
        }
    }
}
