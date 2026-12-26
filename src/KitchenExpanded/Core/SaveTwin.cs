using System;
using System.Collections.Generic;
using System.Linq;

namespace KitchenExpanded.Core;

/// <summary>
/// A stove is saved as the Large Stove it copies, so a save still loads after the mod is removed (the game cannot
/// create a furniture whose id it does not know). The furniture's save has a name field the game only uses for the
/// player, so the stove writes a marker there saying which stove it is and which ids it swapped; on load with the
/// mod present those ids turn back. Without the mod the marker is ignored and the player has a Large Stove.
/// A placed stove cooks on power, and the Large Stove burns fuel, so the cook type its pot was saved with is swapped
/// with the ids. Whether its fuel backup is on goes in the marker too.
/// </summary>
public static class SaveTwin
{
    /// <summary>What every stove's marker starts with.</summary>
    public const string MarkerStart = "KitchenExpanded.Stove";

    private const char Placed = 'a';
    private const char Packed = 'b';
    private const char BackupOn = 'f';

    /// <summary>The fields of one furniture save the swap reads and writes.</summary>
    public struct Fields
    {
        public int AgentConfigId;
        public bool IsBagFurniture;
        public int BagFurnitureConfigId;
        public string? Name;
        /// <summary>The cook type the pot was saved with: 0 when it never cooked.</summary>
        public int CookingType;
        /// <summary>Not in the save itself: whether the stove's fuel backup is on, kept in the marker.</summary>
        public bool IsBackupOn;
    }

    /// <summary>Swaps a stove's ids for its stock twin's and marks them. False when there was nothing of ours to swap.</summary>
    public static bool ToStock(ref Fields save, IReadOnlyList<StoveKind> kinds)
    {
        if (!string.IsNullOrEmpty(save.Name)) return false;

        foreach (var kind in kinds)
        {
            var swapped = "";

            if (save.AgentConfigId == kind.Ids.Furniture)
            {
                save.AgentConfigId = kind.Stock.Furniture;
                swapped += Placed;

                if (save.CookingType == StoveRows.Electric) save.CookingType = StoveRows.BurnsFuel;

                if (save.IsBackupOn) swapped += BackupOn;
            }

            if (save.IsBagFurniture && save.BagFurnitureConfigId == kind.Ids.Furniture)
            {
                save.BagFurnitureConfigId = kind.Stock.Furniture;
                swapped += Packed;
            }

            if (swapped.Length == 0) continue;

            save.Name = kind.SaveMarker + swapped;

            return true;
        }

        return false;
    }

    /// <summary>Turns marked stock ids back into the stove's and clears the marker. False when the save is not a marked stove.</summary>
    public static bool FromStock(ref Fields save, IReadOnlyList<StoveKind> kinds)
    {
        if (save.Name == null) return false;

        foreach (var kind in kinds)
        {
            if (!save.Name.StartsWith(kind.SaveMarker, StringComparison.Ordinal)) continue;

            var swapped = save.Name.Substring(kind.SaveMarker.Length);

            if (swapped.IndexOf(Placed) >= 0 && save.AgentConfigId == kind.Stock.Furniture)
            {
                save.AgentConfigId = kind.Ids.Furniture;

                if (save.CookingType == StoveRows.BurnsFuel) save.CookingType = StoveRows.Electric;

                // Saves from before the backup have no letter for it, so their stoves load with it off.
                save.IsBackupOn = swapped.IndexOf(BackupOn) >= 0;
            }

            if (swapped.IndexOf(Packed) >= 0 && save.IsBagFurniture && save.BagFurnitureConfigId == kind.Stock.Furniture) save.BagFurnitureConfigId = kind.Ids.Furniture;

            save.Name = null;

            return true;
        }

        return false;
    }

    /// <summary>
    /// The stoves a save may turn back into: all but <paramref name="skipped"/>, the ones whose rows could not be added.
    /// Those stay the Large Stoves they were saved as, because the game cannot create a furniture it has no row for.
    /// </summary>
    public static IReadOnlyList<StoveKind> Loadable(IReadOnlyList<StoveKind> kinds, IReadOnlyCollection<StoveKind> skipped) =>
        skipped.Count == 0 ? kinds : kinds.Where(kind => !skipped.Contains(kind)).ToList();
}
