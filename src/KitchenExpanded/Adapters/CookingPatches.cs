using System;
using System.Collections.Generic;
using ExiledToolkit;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using GameCore.HotUpdate.ReduxUI;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using KitchenExpanded.Core;
using Il2CppInts = Il2CppSystem.Collections.Generic.List<int>;
using Il2CppMatches = Il2CppSystem.Collections.Generic.List<Il2CppSystem.ValueTuple<int, Il2CppSystem.Collections.Generic.Dictionary<int, int>>>;

namespace KitchenExpanded.Adapters;

/// <summary>
/// Several dishes in one pot on our stove. Below the Cooking level set in CookingMultiPot_UnlockLevel the game keeps
/// only the first dish it matched, once on the cooking screen (PreMatchRecipes) and again when the pot starts
/// (ValidateClientRecipeIds). While either runs for our stove, that level is lowered so every dish comes back, then put
/// back, and the list is cut to the number the settings allow. CalcBaseCookDuration adds the dishes' times up; ours
/// gives the longest one. Every target was checked in GameAssembly.dll: no relative jump or call in its first 14 bytes.
/// </summary>
internal static unsafe class CookingPatches
{
    private const string UnlockSetting = "CookingMultiPot_UnlockLevel";

    /// <summary>The game's level when the setting's row is missing.</summary>
    private const int ShippedUnlockLevel = 3;

    // A match is { int recipe id; reference }, 16 bytes with its padding.
    private const int MatchSize = 16;

    private static PatchKit? _hooks;
    private static Config_GlobalSetting? _lowered;
    private static float _realLevel;
    private static bool _isScreenHooked;
    private static bool _isStartHooked;

    public static void Apply(PatchKit hooks)
    {
        _hooks = hooks;

        const string oneDish = "the stove makes one dish at a time until the game allows more";

        // Without both, the screen would promise dishes the stove then does not cook, so neither runs alone.
        _isScreenHooked = hooks.Patch(typeof(CookingPatches), typeof(Reducer_Web_Cooking), "PreMatchRecipes", prefix: nameof(BeforeMatch), postfix: nameof(AfterMatch), consequence: oneDish);
        _isStartHooked = hooks.Patch(typeof(CookingPatches), typeof(Furniture), "ValidateClientRecipeIds", prefix: nameof(BeforeStart), postfix: nameof(AfterStart), consequence: oneDish);
        hooks.Patch(typeof(CookingPatches), typeof(Reducer_Web_Cooking), "CalcBaseCookDuration", postfix: nameof(AfterDuration), consequence: "several dishes on the stove take as long as all of them added up");
    }

    private static void BeforeMatch(State_Web_Cooking __0) => Lower(() => StoveRows.OfCookRow(__0?.CookFurnitureId ?? 0));

    private static void AfterMatch(State_Web_Cooking __0, ref Il2CppMatches __result)
    {
        try
        {
            Restore();

            if (__result == null || __0 == null || StoveRows.OfCookRow(__0.CookFurnitureId) is not { } kind) return;

            var allowed = Allowed(kind, __result.Count, __0.CookingLevel);

            if (allowed < __result.Count) __result = __result.GetRange(0, allowed);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("matching the stove's dishes", ex);
        }
    }

    private static void BeforeStart(Config_FurnitureCook __2) => Lower(() => StoveRows.OfCookRow(__2?.ID ?? 0));

    private static void AfterStart(Config_FurnitureCook __2, ref Il2CppInts __result)
    {
        try
        {
            Restore();

            if (__result == null || __2 == null || StoveRows.OfCookRow(__2.ID) is not { } kind) return;

            var allowed = Allowed(kind, __result.Count, CookingLevel());

            if (allowed < __result.Count) __result = __result.GetRange(0, allowed);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("starting the stove's dishes", ex);
        }
    }

    private static void AfterDuration(State_Web_Cooking __0, Config_FurnitureCook __1, Il2CppMatches __2, ref float __result)
    {
        try
        {
            if (__1 == null || __2 == null || StoveRows.OfCookRow(__1.ID) is not { } kind || !CurrentSettings.Of(kind).SideBySide) return;

            if (__0?.HotPotMode?.Value == true) return;

            if (Recipes(__2) is { } recipes && Cooking.SideBySide(CookTimes(recipes), __1.SpeedRate) is { } seconds) __result = seconds;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("timing the stove's dishes", ex);
        }
    }

    private static int Allowed(StoveKind kind, int matched, int level) => Cooking.Dishes(matched, level, UnlockLevel(), CurrentSettings.Of(kind).Dishes);

    /// <summary>Lowers the level the game asks for while it runs for one of our stoves.</summary>
    private static void Lower(Func<StoveKind?> stove)
    {
        try
        {
            // A game method that threw skipped its postfix, so its change may still be in place.
            Restore();

            if (!_isScreenHooked || !_isStartHooked || stove() == null || Setting() is not { } row) return;

            _realLevel = row.Params2;
            _lowered = row;
            row.Params2 = 0;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("allowing several dishes on the stove", ex);
        }
    }

    private static void Restore()
    {
        if (_lowered is not { } row) return;

        _lowered = null;
        row.Params2 = _realLevel;
    }

    private static Config_GlobalSetting? Setting()
    {
        var table = GameSingleton.Existing<ConfigManager>()?._Config_GlobalSetting_Dict;

        return table != null && table.ContainsKey(UnlockSetting) ? table[UnlockSetting] : null;
    }

    private static int UnlockLevel() => Setting() is { } row ? (int)row.Params2 : ShippedUnlockLevel;

    /// <summary>The player's Cooking level, 1 before they have a cooking record, as the game reads it.</summary>
    private static int CookingLevel()
    {
        var player = GameSingleton.Existing<BattleLogicWorld>()?._AgentManager?.GetLeadingRole();

        return player == null ? 1 : AgentTools.GetAgentComponent<CookingRecordComponent>(player)?.CookingLevel ?? 1;
    }

    /// <summary>
    /// The recipe ids of a match list, read from its memory: interop reads the fields of a value tuple as garbage. Null
    /// when the list is not laid out as expected.
    /// </summary>
    private static List<int>? Recipes(Il2CppMatches matches)
    {
        var list = IL2CPP.Il2CppObjectBaseToPtr(matches);

        if (list == IntPtr.Zero) return null;

        var type = IL2CPP.il2cpp_object_get_class(list);
        var itemsAt = RawDictionary.FieldOffset(type, "_items");
        var sizeAt = RawDictionary.FieldOffset(type, "_size");

        if (itemsAt <= 0 || sizeAt <= 0) return null;

        var array = *(IntPtr*)(list + itemsAt);
        var count = *(int*)(list + sizeAt);

        if (array == IntPtr.Zero || IL2CPP.il2cpp_array_element_size(IL2CPP.il2cpp_object_get_class(array)) != MatchSize) return null;

        if (count < 0 || count > IL2CPP.il2cpp_array_length(array)) return null;

        var ids = new List<int>(count);
        var first = array + 4 * IntPtr.Size;

        for (var i = 0; i < count; i++) ids.Add(*(int*)(first + i * MatchSize));

        return ids;
    }

    private static List<int> CookTimes(List<int> recipes)
    {
        var table = GameSingleton.Existing<ConfigManager>()?._Config_CookingRecipe_Dict;
        var times = new List<int>(recipes.Count);

        foreach (var id in recipes) times.Add(table != null && table.ContainsKey(id) ? table[id].CookTime : Cooking.MissingCookTime);

        return times;
    }
}
