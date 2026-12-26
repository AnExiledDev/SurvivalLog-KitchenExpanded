using System;
using System.Collections.Generic;
using ExiledToolkit;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using GameCore.HotUpdate.ReduxUI;
using GameCore.HotUpdate.StrangerTrade;
using Il2CppInterop.Runtime;
using KitchenExpanded.Core;

namespace KitchenExpanded.Adapters;

/// <summary>
/// The stove cooks on power, and on fuel while the power is out and its fuel backup is on (see <see cref="StoveSource"/>).
/// Its cook row runs on power (cook type 2), so the game pauses it when the power goes out. For the length of one game
/// call that should burn fuel, its row is switched to burn fuel (type 1) and back:
/// Cooking_RunningState.Update burns the fuel, Cooking_PausedState.Update resumes on fuel, and Furniture.OnCookingStart
/// starts on fuel. Moving onto fuel mid-cook sets the fuel counted so far, so the first slot burns on from where it was
/// and the time spent on power burns nothing. While it burns fuel, the stove is switched off for power.
/// The cooking screen takes fuel for the stove (Reducer_Web_Cooking.CheckFuelAdmission refuses it for type 2), shows
/// slot 0 burning only while it really burns (Furniture.NotifyCookingFuelUpdated and AE_OpenCookingPanel.Run), and gets
/// the switch from <see cref="StovePage"/>. Every target was checked in GameAssembly.dll: no relative jump or call in its
/// first 14 bytes.
/// </summary>
internal static unsafe class StovePower
{
    private const int Idle = 0;
    private const int Running = 1;
    private const int Paused = 2;
    private const string FuelSaving = "Buff/AE_FuelSavingMultiplier";
    private const string NoBackup = "the Professional Stove cannot burn fuel when the power is out";

    // Whether each stove id is ours, asked every frame a station cooks. Ids are new with every load.
    private static readonly Dictionary<long, bool> IsOursById = new();

    // What each of our stoves cooked on in its last running frame. Missing when it was not running.
    private static readonly Dictionary<long, Source> LastSource = new();

    // Rows switched to burn fuel for one game call, with the cook type each had.
    private static readonly List<(Config_FurnitureCook Row, int Type)> Swapped = new();

    private static PatchKit? _hooks;
    private static BackupSwitches? _backups;
    private static int _ownerIdAt;

    // The game call in progress for one of our stoves. Calls into these methods never nest.
    private static long _callId;
    private static Furniture? _callFurniture;
    private static CookingComponent? _callComp;
    private static Source _callSource;
    private static int _callState;
    private static bool _isStartRefused;

    private static CookingComponent? _hiddenBurn;
    private static Config_FurnitureCook? _zeroedRow;
    private static float _zeroedRate;

    /// <summary>The stove whose cooking screen is open, 0 for none.</summary>
    internal static long OpenId { get; private set; }

    public static void Apply(PatchKit hooks, BackupSwitches backups)
    {
        _hooks = hooks;
        _backups = backups;
        _ownerIdAt = OffsetOf(Il2CppClassPointerStore<NodeArgs>.NativeClassPtr, "<OwnerId>k__BackingField");

        hooks.Patch(typeof(StovePower), typeof(Cooking_RunningState), "Update", prefix: nameof(BeforeRunning), finalizer: nameof(AfterRunning), consequence: NoBackup);
        hooks.Patch(typeof(StovePower), typeof(Cooking_PausedState), "Update", prefix: nameof(BeforePaused), finalizer: nameof(AfterPaused), consequence: NoBackup);
        hooks.Patch(typeof(StovePower), typeof(Furniture), "OnCookingStart", prefix: nameof(BeforeStart), finalizer: nameof(AfterStart), consequence: NoBackup);
        hooks.Patch(typeof(StovePower), typeof(Reducer_Web_Cooking), "CheckFuelAdmission", new[] { typeof(long), typeof(State_Web_Cooking), typeof(State_Data_Item) }, postfix: nameof(AfterFuelCheck), consequence: "fuel cannot be put in the Professional Stove");
        hooks.Patch(typeof(StovePower), typeof(Furniture), "NotifyCookingFuelUpdated", prefix: nameof(BeforeFuelShown), finalizer: nameof(AfterFuelShown), consequence: "the stove's fuel looks like it burns while it cooks on power");
        hooks.Patch(typeof(StovePower), typeof(AE_OpenCookingPanel), "Run", prefix: nameof(BeforeOpen), finalizer: nameof(AfterOpen), consequence: "the stove's fuel looks like it burns while it cooks on power");
        hooks.Patch(typeof(StovePower), typeof(Reducer_Web_Cooking), "RA_Open", postfix: nameof(AfterScreenOpen), consequence: "the cooking screen has no fuel backup switch");
        hooks.Patch(typeof(StovePower), typeof(Reducer_Web_Cooking), "RA_Close", postfix: nameof(AfterScreenClose), consequence: "the cooking screen has no fuel backup switch");
        hooks.Patch(typeof(StovePower), typeof(PowerManager), "SettlePower", postfix: nameof(AfterPowerChange), consequence: "the cooking screen may show the wrong power source until it is opened again");
        hooks.Patch(typeof(StovePower), typeof(PowerManager), "OnNoPowerPermissionChanged", postfix: nameof(AfterPowerChange), consequence: "the cooking screen may show the wrong power source until it is opened again");
        hooks.Patch(typeof(StovePower), typeof(Furniture), "SaveGame", prefix: nameof(BeforeSave), consequence: "without the mod, a stove saved mid-cook may burn more fuel at once");
    }

    /// <summary>A new load gives every stove a new id.</summary>
    public static void Forget()
    {
        IsOursById.Clear();
        LastSource.Clear();
        OpenId = 0;
    }

    /// <summary>The player flipped the switch on the cooking screen.</summary>
    public static void SetBackup(long id, bool isOn)
    {
        if (_backups == null || Stove(id) == null) return;

        _backups.Set(id, isOn);
        Show(id);
    }

    public static bool HasBackupOn(long id) => Stove(id) != null && _backups?.IsOn(id) == true;

    public static bool CanCook(long id) => Stove(id) is { } stove && StoveSource.Cooks(SourceOf(id, stove.Comp));

    // ===== Cooking =====

    private static void BeforeRunning(FsmArgs __0)
    {
        _callId = 0;

        try
        {
            if (__0 == null || !Begin(OwnerId(__0), Running)) return;

            if (_callSource != Source.Fuel) return;

            // Moving onto fuel: the fuel counted so far starts where the first slot is.
            if (!LastSource.TryGetValue(_callId, out var last) || last != Source.Fuel) _callComp!.ConsumedFuelCapacity = FuelSoFar(_callComp);

            SwapToFuel(_callComp!);
        }
        catch (Exception ex)
        {
            Fail("cooking on the stove", ex);
        }
    }

    private static void AfterRunning()
    {
        if (_callId == 0) return;

        try
        {
            Restore();
            Settle();
        }
        catch (Exception ex)
        {
            Fail("cooking on the stove", ex);
        }
    }

    private static void BeforePaused(FsmArgs __0)
    {
        _callId = 0;

        try
        {
            if (__0 == null || !Begin(OwnerId(__0), Paused)) return;

            if (_callSource == Source.Fuel) SwapToFuel(_callComp!);
        }
        catch (Exception ex)
        {
            Fail("resuming the stove", ex);
        }
    }

    private static void AfterPaused()
    {
        if (_callId == 0) return;

        try
        {
            Restore();
            Settle();
        }
        catch (Exception ex)
        {
            Fail("resuming the stove", ex);
        }
    }

    private static bool BeforeStart(Furniture __instance)
    {
        _callId = 0;
        _isStartRefused = false;

        try
        {
            if (__instance == null || !Begin(__instance.InstanceId, Idle, anyState: true)) return true;

            // Counted again from the first running frame.
            LastSource.Remove(_callId);

            if (_callSource == Source.Fuel) SwapToFuel(_callComp!);

            // The game would say there is no power, but the backup is on: say what is missing.
            if (_callSource != Source.PausedNoFuel) return true;

            _isStartRefused = true;
            Ac_PopText_AddPopText.SendAction(Texts.Screen.StartNoFuel.Pick(GameLanguage.IsChinese()));

            return false;
        }
        catch (Exception ex)
        {
            Fail("starting the stove", ex);

            return true;
        }
    }

    private static void AfterStart()
    {
        if (_callId == 0) return;

        try
        {
            var wasSwapped = Swapped.Count > 0;

            Restore();

            // StartCooking keeps the type it was given, and a load stops a mod's station whose type is not its row's.
            if (wasSwapped && _callComp!._CookType_k__BackingField == StoveRows.BurnsFuel) _callComp._CookType_k__BackingField = StoveRows.Electric;

            if (_isStartRefused) _callState = -1;

            Settle();
        }
        catch (Exception ex)
        {
            Fail("starting the stove", ex);
        }
    }

    /// <summary>
    /// Takes in what the game would put in a stove that burns fuel: one burnable item that is not a task item, while
    /// there is a free slot. The game turns everything away from a stove that runs on power, before any of its own
    /// messages, so the checks are made again here.
    /// </summary>
    private static void AfterFuelCheck(long __0, State_Web_Cooking __1, State_Data_Item __2, ref bool __result)
    {
        try
        {
            if (__result || __1 == null || __2 == null || __1.CookType?.Value != StoveRows.Electric || StoveRows.OfCookRow(__1.CookFurnitureId) == null) return;

            if (__2.Cache == null || !__2.Cache.TryGetValue(__0, out var item) || item == null) return;

            if (GameSingleton.Existing<ConfigManager>()?.Get_Config_Item(item.ItemConfigId) is not { Burnable: true } row) return;

            if (GiveAwayRules.IsTaskItem(row.ID))
            {
                var hint = GiveAwayRules.GetTaskItemKeepHint();

                if (!string.IsNullOrEmpty(hint)) Ac_PopText_AddPopText.SendAction(hint);

                return;
            }

            if (Stove(__1.CurrentFurnitureId) is not { } stove || stove.Comp._FuelSlots_k__BackingField is not { } slots) return;

            if (slots.Count < stove.Comp._MaxFuelSlots_k__BackingField) __result = true;
            else Ac_PopText_AddPopText.SendAction(GameKey.Text_SR_Web_Cooking_62);
        }
        catch (Exception ex)
        {
            Fail("putting fuel in the stove", ex);
        }
    }

    // ===== The fuel on the screen =====

    /// <summary>The game animates the first slot burning down whenever the pot cooks. It only burns on fuel.</summary>
    private static void BeforeFuelShown(Furniture __instance, CookingComponent __0)
    {
        _hiddenBurn = null;

        try
        {
            if (__instance == null || __0 == null || !IsOurs(__instance.InstanceId) || !__0._IsCooking_k__BackingField || IsBurning(__instance.InstanceId, __0)) return;

            __0._IsCooking_k__BackingField = false;
            _hiddenBurn = __0;
        }
        catch (Exception ex)
        {
            Fail("showing the stove's fuel", ex);
        }
    }

    private static void AfterFuelShown(Furniture __instance)
    {
        try
        {
            if (_hiddenBurn != null) _hiddenBurn._IsCooking_k__BackingField = true;

            _hiddenBurn = null;

            if (__instance != null && __instance.InstanceId == OpenId) Show(OpenId);
        }
        catch (Exception ex)
        {
            Fail("showing the stove's fuel", ex);
        }
    }

    /// <summary>The screen's first fuel message animates the same way, and only when the row burns some fuel.</summary>
    private static void BeforeOpen(EffectBtArgs __0)
    {
        _zeroedRow = null;

        try
        {
            if (__0 == null || EffectBtArgsExtension.GetAttackerAndTarget(__0).Item2?.TryCast<Furniture>() is not { } furniture) return;

            var id = furniture.InstanceId;

            if (!IsOurs(id) || Stove(id) is not { } stove || IsBurning(id, stove.Comp)) return;

            if (GameSingleton.Existing<ConfigManager>()?.Get_Config_FurnitureCook(stove.Comp._CookFurnitureId_k__BackingField) is not { } row) return;

            _zeroedRow = row;
            _zeroedRate = row.FuelRate;
            row.FuelRate = 0f;
        }
        catch (Exception ex)
        {
            Fail("opening the stove's screen", ex);
        }
    }

    private static void AfterOpen()
    {
        if (_zeroedRow == null) return;

        _zeroedRow.FuelRate = _zeroedRate;
        _zeroedRow = null;
    }

    private static void AfterScreenOpen(State_Web_Cooking __result)
    {
        try
        {
            OpenId = __result != null && StoveRows.OfCookRow(__result.CookFurnitureId) != null ? __result.CurrentFurnitureId : 0;

            if (OpenId == 0) StovePage.Show(null);
            else Show(OpenId);
        }
        catch (Exception ex)
        {
            Fail("opening the stove's screen", ex);
        }
    }

    private static void AfterScreenClose()
    {
        try
        {
            if (OpenId == 0) return;

            OpenId = 0;
            StovePage.Show(null);
        }
        catch (Exception ex)
        {
            Fail("closing the stove's screen", ex);
        }
    }

    /// <summary>While the screen is open, its line follows the power going out and coming back.</summary>
    private static void AfterPowerChange()
    {
        if (OpenId == 0) return;

        try
        {
            Show(OpenId);
        }
        catch (Exception ex)
        {
            Fail("showing the stove's power", ex);
        }
    }

    /// <summary>
    /// A cook on power never counts fuel. The save gets the count a Large Stove would have at this point, so a game
    /// without the mod burns on from the first slot instead of burning the whole cook's fuel at once.
    /// </summary>
    private static void BeforeSave(Furniture __instance)
    {
        try
        {
            if (__instance == null || !IsOurs(__instance.InstanceId) || Stove(__instance.InstanceId) is not { } stove) return;

            if (!stove.Comp._IsCooking_k__BackingField || IsBurning(__instance.InstanceId, stove.Comp)) return;

            stove.Comp.ConsumedFuelCapacity = FuelSoFar(stove.Comp);
        }
        catch (Exception ex)
        {
            Fail("saving the stove's fuel", ex);
        }
    }

    // ===== Shared =====

    /// <summary>Starts a game call for one of our stoves in <paramref name="state"/>. False for anything else.</summary>
    private static bool Begin(long id, int state, bool anyState = false)
    {
        if (!IsOurs(id) || Stove(id) is not { } stove) return false;

        var current = (int)stove.Comp._State_k__BackingField;

        if (!anyState && current != state) return false;

        Restore();

        _callId = id;
        _callFurniture = stove.Furniture;
        _callComp = stove.Comp;
        _callState = current;
        _callSource = SourceOf(id, stove.Comp);

        return true;
    }

    /// <summary>After a game call: what changed is passed on to the power, the fuel on the screen and the switch's line.</summary>
    private static void Settle()
    {
        var id = _callId;
        var comp = _callComp!;
        var furniture = _callFurniture!;
        var state = (int)comp._State_k__BackingField;

        _callId = 0;

        var hadSource = LastSource.TryGetValue(id, out var last);
        var isChanged = state != _callState;

        if (state == Running)
        {
            // The source the call ran on. A stove that paused is not running, so it never gets here with a pause.
            isChanged |= !hadSource || last != _callSource;
            LastSource[id] = _callSource;
        }
        else if (hadSource)
        {
            isChanged = true;
            LastSource.Remove(id);
        }

        if (!isChanged) return;

        SwitchForPower(id, state == Running && _callSource == Source.Electric);
        furniture.NotifyCookingFuelUpdated(comp);
        Show(id);
    }

    /// <summary>
    /// The game switches a station that cooks on power on when it starts or resumes, and off when it pauses or finishes.
    /// On fuel it stays off. A switch recounts the whole grid, so it is only made when it differs.
    /// </summary>
    private static void SwitchForPower(long id, bool isOn)
    {
        if (GameSingleton.Existing<BattleLogicWorld>()?._PowerManager is not { } power || power.IsConsumerOn(id) == isOn) return;

        power.SetConsumerSwitch(id, isOn);
    }

    private static void SwapToFuel(CookingComponent comp)
    {
        Swap(comp.GetCookFurnitureConfig());
        Swap(GameSingleton.Existing<ConfigManager>()?.Get_Config_FurnitureCook(comp._CookFurnitureId_k__BackingField));
    }

    private static void Swap(Config_FurnitureCook? row)
    {
        if (row == null || row.CookType != StoveRows.Electric) return;

        Swapped.Add((row, row.CookType));
        row.CookType = StoveRows.BurnsFuel;
    }

    private static void Restore()
    {
        for (var i = Swapped.Count - 1; i >= 0; i--) Swapped[i].Row.CookType = Swapped[i].Type;

        Swapped.Clear();
    }

    /// <summary>The fuel the game should count as burned so the first slot burns on from where it is.</summary>
    private static float FuelSoFar(CookingComponent comp)
    {
        var row = comp.GetCookFurnitureConfig();
        var rate = (1f - Cooking_RunningState.GetTalentEffectRatio(FuelSaving)) * (row?.FuelRate ?? 0f);
        var slots = comp._FuelSlots_k__BackingField;
        var first = slots != null && slots.Count > 0 ? slots[0] : null;

        return StoveSource.BurnedSoFar(comp.GetCookingProgress(), comp._CookDuration_k__BackingField, rate, first?.BurnValue ?? 0, first?.BurnProgress ?? 0f);
    }

    private static bool IsBurning(long id, CookingComponent comp) =>
        (int)comp._State_k__BackingField == Running && LastSource.TryGetValue(id, out var source) && source == Source.Fuel;

    private static Source SourceOf(long id, CookingComponent comp)
    {
        var isPowerOff = GameSingleton.Existing<BattleLogicWorld>()?._PowerManager?.IsPowerOff() ?? false;
        var slots = comp._FuelSlots_k__BackingField;

        return StoveSource.Choose(isPowerOff, _backups?.IsOn(id) == true, slots != null && slots.Count > 0);
    }

    /// <summary>Sends the switch's state to the open screen, when this stove is the one open.</summary>
    private static void Show(long id)
    {
        if (id == 0 || id != OpenId) return;

        if (Stove(id) is not { } stove)
        {
            StovePage.Show(null);

            return;
        }

        var comp = stove.Comp;
        var source = (int)comp._State_k__BackingField == Running && LastSource.TryGetValue(id, out var last) ? last : SourceOf(id, comp);
        var slots = comp._FuelSlots_k__BackingField;
        var canTakeFirst = slots != null && slots.Count > 0 && !IsBurning(id, comp);

        StovePage.Show(new StoveScreen(id, _backups?.IsOn(id) == true, source, canTakeFirst));
    }

    private static bool IsOurs(long id)
    {
        if (id == 0) return false;

        if (IsOursById.TryGetValue(id, out var isOurs)) return isOurs;

        // Not cached until the stove exists: a lookup before the game made it says nothing.
        if (Agent(id) is not { } furniture) return false;

        isOurs = AgentTools.GetAgentComponent<CookingComponent>(furniture) is { } comp && StoveRows.OfCookRow(comp._CookFurnitureId_k__BackingField) != null;
        IsOursById[id] = isOurs;

        return isOurs;
    }

    private static (Furniture Furniture, CookingComponent Comp)? Stove(long id)
    {
        if (!IsOurs(id) || Agent(id) is not { } furniture || AgentTools.GetAgentComponent<CookingComponent>(furniture) is not { } comp) return null;

        return (furniture, comp);
    }

    private static Furniture? Agent(long id) => GameSingleton.Existing<BattleLogicWorld>()?._AgentManager?.GetAgent(id)?.TryCast<Furniture>();

    // The backing field, not the property: this runs every frame for every station that cooks.
    private static long OwnerId(FsmArgs args) => _ownerIdAt > 0 ? *(long*)((byte*)args.Pointer + _ownerIdAt) : args.OwnerId;

    private static int OffsetOf(IntPtr declaringClass, string name)
    {
        var field = declaringClass == IntPtr.Zero ? IntPtr.Zero : IL2CPP.GetIl2CppField(declaringClass, name);

        return field == IntPtr.Zero ? 0 : (int)IL2CPP.il2cpp_field_get_offset(field);
    }

    private static void Fail(string doing, Exception ex)
    {
        Restore();
        _callId = 0;
        _hooks?.Fail(doing, ex);
    }
}
