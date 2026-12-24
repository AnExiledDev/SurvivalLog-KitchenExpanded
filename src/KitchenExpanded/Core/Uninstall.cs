using System.Collections.Generic;

namespace KitchenExpanded.Core;

/// <summary>
/// What Uninstall prep turns the stoves' ids into, so a save made with it on loads cleanly without the mod. A
/// game without the mod drops an item it does not know when it loads, so a stove package becomes a Large Stove
/// package (ours are copies of it, so its size and weight stay the same). A shop
/// stops selling the stoves, and the pre-disaster purchase record counts each one bought as a Large Stove.
/// Placed and packed stoves need nothing here: every save already writes them as Large Stoves.
/// </summary>
public static class Uninstall
{
    /// <summary>
    /// The Large Stove package a stove package becomes, or null for any other item. A coloured package becomes the Large
    /// Stove package of the same colour.
    /// </summary>
    public static int? StockItem(int itemId, IReadOnlyList<StoveKind> kinds)
    {
        for (var i = 0; i < kinds.Count; i++)
            if (kinds[i].Ids.Item == itemId) return kinds[i].Stock.Item;

        return Dyes.OfPackage(itemId, kinds) is var (_, dye) ? Dyes.StockIds(dye).Item : null;
    }

    /// <summary>The Large Stove a stove's furniture id becomes, or null for any other furniture.</summary>
    public static int? StockFurniture(int furnitureId, IReadOnlyList<StoveKind> kinds)
    {
        for (var i = 0; i < kinds.Count; i++)
            if (kinds[i].Ids.Furniture == furnitureId) return kinds[i].Stock.Furniture;

        return null;
    }

    /// <summary>Every recipe the stoves add: the plain one and one for each dye.</summary>
    public static IEnumerable<int> RecipesOf(IReadOnlyList<StoveKind> kinds)
    {
        foreach (var kind in kinds)
        {
            yield return kind.Ids.Recipe;

            foreach (var dye in Dyes.All) yield return Dyes.Ids(kind.Ids, dye).Recipe;
        }
    }

    /// <summary>
    /// The moves that turn the stoves in a purchase record into Large Stoves: take <c>Count</c> off
    /// <c>From</c> and add it to <c>To</c>. Records of anything else stay as they are.
    /// </summary>
    public static List<(int From, int To, int Count)> LedgerMoves(IEnumerable<KeyValuePair<int, int>> records, IReadOnlyList<StoveKind> kinds)
    {
        var moves = new List<(int From, int To, int Count)>();

        foreach (var record in records)
            if (record.Value > 0 && StockFurniture(record.Key, kinds) is int stock) moves.Add((record.Key, stock, record.Value));

        return moves;
    }
}
