using System;
using System.Collections.Generic;
using ExiledToolkit.Game;
using GameCore.HotUpdate.Battle.Logic;
using GameCore.HotUpdate.Battle.Show;
using KitchenExpanded.Core;
using UnityEngine;
using Il2CppInts = Il2CppSystem.Collections.Generic.List<int>;
using Object = UnityEngine.Object;

namespace KitchenExpanded.Adapters;

/// <summary>
/// Moves the stoves in the world. The game tells a stove's model when it starts, stops, has food ready and has its food
/// taken, and how far the pot is; these hooks listen to that. Between those, only a stove that is moving is drawn.
/// </summary>
internal static class StoveRigs
{
    // The states the game puts a stove's model in (AgentModel.ApplyModelState).
    private const string Lighting = "StateB_Open";
    private const string Running = "StateC_Run";
    private const string Stopped = "StateA_Stop";
    private const string Done = "StateD_Close";

    private static readonly Dictionary<IntPtr, Rig> Rigs = new();
    private static Action<string> _log = _ => { };
    private static bool _hasFailed;

    /// <param name="log">For a hook that fails while the game runs; one that cannot be placed is logged by <paramref name="hooks"/>.</param>
    public static void Apply(PatchKit hooks, Action<string> log)
    {
        const string ifMissed = "the stove's flames, fan, lids and timer may not match what it is doing";

        _log = log;

        hooks.Patch(typeof(StoveRigs), typeof(AgentModel), "ApplyModelState", postfix: nameof(AfterState), consequence: ifMissed);
        hooks.Patch(typeof(StoveRigs), typeof(AgentModel), "OnCookingProgressUpdate", postfix: nameof(AfterProgress), consequence: ifMissed);
        hooks.Patch(typeof(StoveRigs), typeof(AgentModel), "OnCookingReadyProducts", postfix: nameof(AfterReady), consequence: ifMissed);
        hooks.Patch(typeof(StoveRigs), typeof(AgentModel), "Furniture_HideHeadBar", postfix: nameof(AfterTaken), consequence: ifMissed);
        hooks.Patch(typeof(StoveRigs), typeof(AgentModel), "OnDestroy", prefix: nameof(BeforeDestroy), consequence: ifMissed);
    }

    private static void AfterState(AgentModel __instance, string __0)
    {
        if (MotionOf(__instance) is not { } motion) return;

        if (__0 is Lighting or Running) motion.Cook();
        else if (__0 is Stopped or Done) motion.Stop();
    }

    private static void AfterProgress(AgentModel __instance, float __0, float __1)
    {
        if (MotionOf(__instance) is not { } motion) return;

        // The game sends a total below 0 once the food is done.
        if (__0 < 0f)
        {
            motion.FoodReady();

            return;
        }

        // A model that came up while its stove was already cooking gets this before any state.
        if (!motion.IsCooking) motion.Cook();

        if (motion.Dishes == 0) motion.Dishes = DishesOn(__instance);

        motion.SetProgress(__0, __1);
    }

    private static void AfterReady(AgentModel __instance)
    {
        if (MotionOf(__instance) is not { } motion) return;

        if (motion.Dishes == 0) motion.Dishes = Math.Max(1, DishesOn(__instance));

        motion.FoodReady();
    }

    private static void AfterTaken(AgentModel __instance) => MotionOf(__instance)?.FoodTaken();

    // The game may use the model again for another stove, so it goes back to cold.
    private static void BeforeDestroy(AgentModel __instance) => MotionOf(__instance, makesRig: false)?.Reset();

    /// <summary>The motion of the stove this model shows, or null for any other furniture, person or pet.</summary>
    private static StoveMotion? MotionOf(AgentModel? model, bool makesRig = true)
    {
        try
        {
            return model == null || StoveRows.OfFurniture(model.configId) == null ? null : RigOf(model, makesRig)?.Motion;
        }
        catch (Exception ex)
        {
            Fail(ex);

            return null;
        }
    }

    private static void Fail(Exception ex)
    {
        if (!_hasFailed) _log("a stove's motion could not follow the game: " + ex);

        _hasFailed = true;
    }

    private static Rig? RigOf(AgentModel model, bool makes)
    {
        var body = model.Obj;

        if (body == null) return null;

        if (Rigs.TryGetValue(body.Pointer, out var rig) && !rig.IsGone) return rig;

        // The stove has the Large Stove's look when its own could not be built, and nothing to move then.
        var ours = makes ? body.transform.Find(StoveModel.ModelName) : null;

        return ours == null ? null : Rigs[body.Pointer] = new Rig(ours);
    }

    private static int DishesOn(AgentModel model)
    {
        try
        {
            var agent = GameSingleton.Existing<BattleLogicWorld>()?._AgentManager?.GetAgent(model.logicInstanceId);

            return agent == null ? 0 : AgentTools.GetAgentComponent<CookingComponent>(agent)?.MatchedRecipeIds?.Count ?? 0;
        }
        catch (Exception ex)
        {
            Fail(ex);

            return 1;
        }
    }

    /// <summary>
    /// Called every frame on the main thread. Returns at once when there is no stove, and passes over a cold one. The
    /// fan, the glow and the timer move smoothly between the game's cooking events, and no game event fires per frame,
    /// so this has to run each frame while a stove is in the world.
    /// </summary>
    public static void Animate()
    {
        if (Rigs.Count == 0) return;

        var seconds = Time.deltaTime;
        List<IntPtr>? gone = null;

        foreach (var pair in Rigs)
        {
            if (pair.Value.IsGone) (gone ??= new List<IntPtr>()).Add(pair.Key);
            else if (pair.Value.Motion.Step(seconds)) pair.Value.Draw();
        }

        if (gone == null) return;

        foreach (var key in gone)
        {
            Rigs[key].Drop();
            Rigs.Remove(key);
        }
    }

    /// <summary>One stove in the world: its moving parts, and glowing materials of its own so two stoves can differ.</summary>
    private sealed class Rig
    {
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private static readonly Color Orange = new Color32(0xff, 0x9a, 0x26, 0xff);
        private static readonly Color Green = new Color32(0x35, 0xff, 0x62, 0xff);
        private static readonly Color TimerOrange = new Color32(0xff, 0xa5, 0x3a, 0xff);
        private static readonly Color TimerGreen = new Color32(0x46, 0xff, 0x70, 0xff);
        private static readonly Color ElementRed = new Color32(0xff, 0x2a, 0x04, 0xff);
        private static readonly Color OvenWhite = new Color32(0xff, 0xc8, 0x78, 0xff);
        private static readonly Color HoodWhite = new Color32(0xff, 0xe9, 0xc4, 0xff);

        private readonly Transform _body;
        private readonly Dictionary<string, Material> _glows = new();
        private readonly Dish[] _dishes;
        private readonly GameObject[] _digits;
        private readonly MeshFilter[] _digitMeshes;
        private readonly int[] _shown;
        private readonly Transform _fan;

        public Rig(Transform body)
        {
            _body = body;
            _dishes = new Dish[StoveMotion.DishCount];

            for (var i = 0; i < _dishes.Length; i++) _dishes[i] = new Dish(body, i);

            _fan = body.Find(StoveParts.Fan);
            _digits = new GameObject[StoveParts.Digits.Count];
            _digitMeshes = new MeshFilter[_digits.Length];
            _shown = new int[_digits.Length];

            for (var i = 0; i < _digits.Length; i++)
            {
                _digits[i] = body.Find(StoveParts.Digits[i]).gameObject;
                _digitMeshes[i] = _digits[i].GetComponentInChildren<MeshFilter>(true);
                _shown[i] = -1;
            }

            foreach (var renderer in body.GetComponentsInChildren<MeshRenderer>(true)) OwnGlow(renderer);
        }

        public StoveMotion Motion { get; } = new();

        // Unity's == null asks the game every frame; a zero cached pointer gives the same answer without the call.
        public bool IsGone => _body is null || _body.WasCollected || _body.m_CachedPtr == IntPtr.Zero;

        private void OwnGlow(MeshRenderer renderer)
        {
            var shared = renderer.sharedMaterial;

            if (shared == null || StoveModel.GlowOf(shared.name) is not { } glow) return;

            if (!_glows.TryGetValue(glow, out var own)) _glows[glow] = own = new Material(shared);

            renderer.sharedMaterial = own;
        }

        public void Draw()
        {
            for (var i = 0; i < _dishes.Length; i++) _dishes[i].Draw(Motion, i);

            Glow(StoveParts.OvenLamp, OvenWhite, Motion.OvenLamp);
            Glow(StoveParts.Element, ElementRed, Motion.Element);
            Glow(StoveParts.HoodLamp, HoodWhite, Motion.HoodLamp);
            Glow(StoveParts.Beacon, Motion.IsReady ? Green : Orange, Motion.Beacon);
            Glow(StoveParts.Digit, Motion.IsReady ? TimerGreen : TimerOrange, Motion.Timer);

            _fan.localRotation = Quaternion.AngleAxis(Motion.FanAngle, Vector3.up);

            var minutes = Motion.IsReady ? 0 : Motion.MinutesLeft;

            for (var place = 0; place < _digits.Length; place++)
            {
                Show(_digits[place], Motion.IsCooking || Motion.IsReady);

                var cell = TimerDigits.Cell(minutes, place);

                if (_shown[place] == cell || StoveModel.DigitMesh(cell) is not { } mesh) continue;

                _digitMeshes[place].sharedMesh = mesh;
                _shown[place] = cell;
            }
        }

        private void Glow(string material, Color colour, float strength)
        {
            if (_glows.TryGetValue(material, out var own)) own.SetColor(EmissionColor, colour * strength);
        }

        public void Drop()
        {
            foreach (var material in _glows.Values)
                if (material != null) Object.Destroy(material);
        }
    }

    /// <summary>The parts one dish uses.</summary>
    private sealed class Dish
    {
        private readonly Transform[] _flames;
        private readonly GameObject[] _food;
        private readonly GameObject _oven;
        private readonly Transform _lid;
        private readonly Vector3 _lidRest;
        private readonly GameObject[] _steamHolders;
        private readonly ParticleSystem?[] _steam;
        private bool _isSteaming;

        public Dish(Transform body, int index)
        {
            var parts = StoveParts.Dishes[index];

            _flames = Array.ConvertAll(parts.Flames, name => body.Find(name));
            _food = Array.ConvertAll(parts.Food, name => body.Find(name).gameObject);
            _oven = body.Find(parts.Oven).gameObject;
            _lid = body.Find(parts.Lid);
            _lidRest = _lid.localPosition;

            var holders = new List<GameObject>();

            for (var i = 0; body.Find(StoveModel.SteamName(index, i)) is { } steam && steam != null; i++) holders.Add(steam.gameObject);

            _steamHolders = holders.ToArray();
            _steam = Array.ConvertAll(_steamHolders, holder => holder.GetComponentInChildren<ParticleSystem>(true));
        }

        public void Draw(StoveMotion motion, int index)
        {
            var heat = motion.Heat(index);

            for (var i = 0; i < _flames.Length; i++)
            {
                var (wide, high, turn) = motion.Flame(index, i);

                Show(_flames[i].gameObject, heat > 0f);
                _flames[i].localScale = new Vector3(wide, high, wide);
                _flames[i].localRotation = Quaternion.AngleAxis(turn, Vector3.up);
            }

            var (lift, tiltX, tiltZ) = motion.Lid(index);

            _lid.localPosition = _lidRest + new Vector3(0f, lift, 0f);
            _lid.localRotation = Quaternion.Euler(tiltX, 0f, tiltZ);

            foreach (var food in _food) Show(food, motion.ShowsFood(index));

            Show(_oven, heat > 0.02f);
            Steam(motion.IsOn(index));
        }

        // Stopping lets the steam already in the air drift off.
        private void Steam(bool isOn)
        {
            if (_isSteaming == isOn) return;

            _isSteaming = isOn;

            for (var i = 0; i < _steam.Length; i++)
            {
                if (isOn) _steamHolders[i].SetActive(true);

                if (_steam[i] == null) continue;

                if (isOn) _steam[i]!.Play(true);
                else _steam[i]!.Stop(true);
            }
        }
    }

    private static void Show(GameObject part, bool isShown)
    {
        if (part.activeSelf != isShown) part.SetActive(isShown);
    }
}
