using System;
using System.Collections.Generic;

namespace KitchenExpanded.Core;

/// <summary>
/// Which stoves have their fuel backup on, by the id the game gives each placed stove. The game hands out new ids each
/// time it loads a save, after it has read the saves, so a stove loaded with its backup on is held by a way to ask for
/// its new id until it has one.
/// </summary>
public sealed class BackupSwitches
{
    private readonly HashSet<long> _on = new();
    private readonly List<Func<long>> _waiting = new();

    /// <summary>Forgets every stove. A new load gives every stove a new id.</summary>
    public void Clear()
    {
        _on.Clear();
        _waiting.Clear();
    }

    /// <summary>A stove loaded with its backup on. <paramref name="newId"/> is 0 until the game has made the stove.</summary>
    public void Loaded(Func<long> newId) => _waiting.Add(newId);

    public bool IsOn(long id)
    {
        Settle();

        return _on.Contains(id);
    }

    public void Set(long id, bool isOn)
    {
        Settle();

        if (isOn) _on.Add(id);
        else _on.Remove(id);
    }

    private void Settle()
    {
        for (var i = _waiting.Count - 1; i >= 0; i--)
        {
            var id = _waiting[i]();

            if (id == 0) continue;

            _on.Add(id);
            _waiting.RemoveAt(i);
        }
    }
}
