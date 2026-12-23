using System;
using System.Collections.Generic;
using System.Linq;
using KitchenExpanded.Core;

namespace KitchenExpanded.Adapters;

/// <summary>
/// The settings each stove runs on now, in the order of <see cref="StoveRows.All"/>. A change replaces the whole
/// list, so a reader always sees one complete set and the table check sees a change by the list itself.
/// </summary>
internal static class CurrentSettings
{
    private static StoveSettings[] _current = StoveRows.All.Select(kind => kind.Defaults).ToArray();

    public static IReadOnlyList<StoveSettings> Current => _current;

    public static StoveSettings Of(StoveKind kind) => _current[IndexOf(kind)];

    public static void Set(StoveKind kind, StoveSettings settings)
    {
        var next = (StoveSettings[])_current.Clone();

        next[IndexOf(kind)] = settings;
        _current = next;
    }

    private static int IndexOf(StoveKind kind)
    {
        for (var i = 0; i < StoveRows.All.Count; i++)
            if (ReferenceEquals(StoveRows.All[i], kind)) return i;

        throw new ArgumentException(kind.Name + " is not one of the mod's stoves", nameof(kind));
    }
}
