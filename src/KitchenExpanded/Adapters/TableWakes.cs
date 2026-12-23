using System.Threading;
using GameCore.HotUpdate;
using ExiledToolkit.Game;

namespace KitchenExpanded.Adapters;

/// <summary>
/// Wakes the table check when what it reads may have changed. ConfigManager.Initialize loads the tables and both
/// languages, then calls InitTowerWaveRewardTiers as its very last step. A setting change
/// wakes the check too. If the hook cannot go in, the check wakes every second instead. The target was checked in
/// GameAssembly.dll: no relative jump or call in its first 14 bytes.
/// Never hook the MoveNext of an async method here: those are structs, the hook runs the game's code on a copy, and
/// the game then loads its tables over and over.
/// </summary>
internal static class TableWakes
{
    private static int _count;

    /// <summary>How many wakes there have been. Goes up from any thread.</summary>
    public static int Count => Volatile.Read(ref _count);

    public static bool IsPolling { get; private set; }

    public static void Wake() => Interlocked.Increment(ref _count);

    public static void Apply(PatchKit hooks)
    {
        var isPlaced = hooks.Patch(typeof(TableWakes), typeof(ConfigManager), "InitTowerWaveRewardTiers", postfix: nameof(AfterLoad), consequence: "the stoves' rows are checked every second instead");

        if (!isPlaced) IsPolling = true;
    }

    private static void AfterLoad() => Wake();
}
