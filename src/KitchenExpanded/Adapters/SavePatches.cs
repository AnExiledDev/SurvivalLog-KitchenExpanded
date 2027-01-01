using System;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using ExiledToolkit.Game;
using KitchenExpanded.Core;
using Il2CppAgentSaves = Il2CppSystem.Collections.Generic.List<GameCore.HotUpdate.AgentSave>;

namespace KitchenExpanded.Adapters;

/// <summary>
/// Saves each stove as the Large Stove it copies and turns it back on load (see <see cref="SaveTwin"/>). The furniture and
/// packed-furniture saves are hooked after they write their ids; the load is hooked where the game gathers a chapter's
/// saves before creating them; moving furniture between chapters clones a save without its name, so the clone gets the
/// marker back. AgentManager.SaveGame keeps the chapter's list from the last load when no agent is alive at all, and
/// that list holds the stoves as loaded, so they are turned back into Large Stoves there. Each stove's fuel backup switch
/// rides in the marker, and comes back onto the stove the game makes from that save. Every target was checked in
/// GameAssembly.dll: no relative jump or call in its first 14 bytes.
/// </summary>
internal static class SavePatches
{
    private const string IfMissed = "stoves may not save as Large Stoves";

    private static PatchKit? _hooks;
    private static BackupSwitches? _backups;

    public static void Apply(PatchKit hooks, BackupSwitches backups)
    {
        _hooks = hooks;
        _backups = backups;

        hooks.Patch(typeof(SavePatches), typeof(Furniture), "SaveGame", postfix: nameof(SaveAsStock), consequence: IfMissed);
        hooks.Patch(typeof(SavePatches), typeof(BagFurniture), "SaveGame", postfix: nameof(SaveAsStock), consequence: IfMissed);
        hooks.Patch(typeof(SavePatches), typeof(AgentManager), "DeduplicateAgentSavesForLoad", prefix: nameof(LoadAsOurs), consequence: IfMissed);
        hooks.Patch(typeof(SavePatches), typeof(GameSaveManager), "CloneAgentSave", postfix: nameof(KeepMarkerOnClone), consequence: IfMissed);
        hooks.Patch(typeof(SavePatches), typeof(AgentManager), "SaveGame", new[] { typeof(SaveChildData), typeof(int) }, postfix: nameof(ChapterAsStock), consequence: IfMissed);
    }

    private static void SaveAsStock(AgentSave __0)
    {
        try
        {
            if (__0 == null) return;

            // This runs for every furniture on every save, so anything that is not a stove stops here, before the
            // name and the rest are read.
            if (!StoveRows.HasStove(__0.AgentConfigId, __0.IsBagFurniture, __0.BagFurnitureConfigId)) return;

            var fields = Read(__0);

            // Uninstall prep saves every stove with its backup off, so the marker holds only what a Large Stove needs.
            fields.IsBackupOn = !UninstallPrep.IsOn && IsBackupOn(__0);

            if (SaveTwin.ToStock(ref fields, StoveRows.All)) Write(__0, fields);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("saving a stove as a Large Stove", ex);
        }
    }

    /// <summary>
    /// After a normal save every entry is a fresh one that is already a Large Stove, so nothing changes. When SaveGame
    /// kept the list from the last load instead, its stoves become Large Stoves here.
    /// </summary>
    private static void ChapterAsStock(SaveChildData __0, int __1)
    {
        try
        {
            Il2CppAgentSaves? list = null;

            if (__0?._ChapterAgentMap_k__BackingField?.TryGetValue(__1, out list) != true || list == null) return;

            for (var i = 0; i < list.Count; i++)
                if (list[i] is { } save) SaveAsStock(save);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("saving a stove as a Large Stove", ex);
        }
    }

    private static void LoadAsOurs(Il2CppAgentSaves __0)
    {
        try
        {
            // Every load gives the stoves new ids, so the switches from the last one no longer point at the right stoves.
            _backups?.Clear();
            StovePower.Forget();

            if (__0 == null) return;

            var kinds = SaveTwin.Loadable(StoveRows.All, StoveTables.Skipped);

            for (var i = 0; i < __0.Count; i++)
            {
                var save = __0[i];

                if (save == null) continue;

                var fields = Read(save);

                if (!SaveTwin.FromStock(ref fields, kinds)) continue;

                Write(save, fields);

                // StartBattle writes the id it gives the stove into NewInstanceId once it has made it.
                if (fields.IsBackupOn) _backups?.Loaded(() => save.NewInstanceId);
            }
        }
        catch (Exception ex)
        {
            _hooks?.Fail("loading a Large Stove back as our stove", ex);
        }
    }

    private static void KeepMarkerOnClone(AgentSave __0, AgentSave __result)
    {
        try
        {
            if (__0?.Name != null && __result != null && __0.Name.StartsWith(SaveTwin.MarkerStart, StringComparison.Ordinal)) __result.Name = __0.Name;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("keeping a stove through a chapter move", ex);
        }
    }

    /// <summary>
    /// A fresh save carries the stove's id. A save kept from the last load carries the id the stove had in that save, and
    /// the id it was given on load in NewInstanceId.
    /// </summary>
    private static bool IsBackupOn(AgentSave save)
    {
        if (_backups == null) return false;

        return _backups.IsOn(save.SaveInstanceId) || (save.NewInstanceId != 0 && _backups.IsOn(save.NewInstanceId));
    }

    private static SaveTwin.Fields Read(AgentSave save) => new()
    {
        AgentConfigId = save.AgentConfigId,
        IsBagFurniture = save.IsBagFurniture,
        BagFurnitureConfigId = save.BagFurnitureConfigId,
        Name = save.Name,
        CookingType = save.CookingType,
    };

    private static void Write(AgentSave save, SaveTwin.Fields fields)
    {
        save.AgentConfigId = fields.AgentConfigId;
        save.BagFurnitureConfigId = fields.BagFurnitureConfigId;
        save.Name = fields.Name;
        save.CookingType = fields.CookingType;
    }
}
