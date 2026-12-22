using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using JbMods.TimsExtensions.Logic;
using JbMods.TimsExtensions.Patching;
using UnityEngine;

namespace JbMods.TimsExtensions.Features
{
    /// <summary>
    /// Stops TIMS from pushing hotkey bars (e.g. the ExtraSlots quick slots) off the screen when a chest
    /// or the inventory is opened. Replaces TIMS's Tray.Follower.LateUpdate with the same behaviour but
    /// a tolerant "was it moved by another mod" check.
    /// </summary>
    internal sealed class HotbarFollowerFix : Feature
    {
        private static ManualLogSource _log;
        private static ConfigEntry<bool> _debug;
        private static AccessTools.FieldRef<RectTransform> _playerPanel;
        private static Func<Vector3> _shift;
        private static readonly Dictionary<int, float> NextLog = new Dictionary<int, float>();

        public HotbarFollowerFix(ManualLogSource log, ConfigEntry<bool> debug)
        {
            _log = log;
            _debug = debug;
        }

        public override string Name => "Hotbar position fix";

        public override IEnumerable<PatchTarget> Targets => Patching.Targets.HotbarFollower.All;

        protected override void Apply(Harmony harmony)
        {
            _playerPanel = AccessTools.StaticFieldRefAccess<RectTransform>(Resolver.Field(Patching.Targets.HotbarFollower.PlayerPanel));
            _shift = AccessTools.MethodDelegate<Func<Vector3>>(Resolver.Method(Patching.Targets.HotbarFollower.Moved));
            harmony.Patch(
                Resolver.Method(Patching.Targets.HotbarFollower.LateUpdate),
                prefix: new HarmonyMethod(typeof(HotbarFollowerFix), nameof(LateUpdatePrefix)));
        }

        // Field names follow Harmony's injection convention: "___" + "_unmoved" / "_placed".
        private static bool LateUpdatePrefix(MonoBehaviour __instance, ref Vector3 ____unmoved, ref Vector3 ____placed)
        {
            var bar = __instance.transform;
            var hasPanel = _playerPanel() != null;
            var shiftLength = hasPanel ? _shift().magnitude : 0f;
            var difference = bar.position - ____placed;

            if (FollowerMath.MovedByOthers(difference.x, difference.y, difference.z, shiftLength))
            {
                LogMove(__instance, difference.magnitude);
                ____unmoved = bar.position;
            }

            ____placed = ____unmoved + (hasPanel && InventoryGui.IsVisible() ? _shift() : Vector3.zero);
            bar.position = ____placed;
            return false;
        }

        private static void LogMove(MonoBehaviour bar, float distance)
        {
            if (!_debug.Value)
            {
                return;
            }

            var id = bar.GetInstanceID();
            if (NextLog.TryGetValue(id, out var next) && Time.unscaledTime < next)
            {
                return;
            }

            NextLog[id] = Time.unscaledTime + 1f;
            _log.LogInfo($"Hotbar '{bar.name}' was moved by something else ({distance:0.###} units); keeping its new position");
        }
    }
}
