using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using JbMods.TimsExtensions.Patching;
using UnityEngine;
using A = JbMods.TimsExtensions.Patching.Targets.ChestAccess;

namespace JbMods.TimsExtensions.Features
{
    /// <summary>
    /// Fixes false "A chest with the materials is in use" messages when building or crafting from chests.
    ///
    /// TIMS only takes materials from chests this player's game controls (owns), and asks the current owner
    /// for control. Vanilla ignores that request if ownership moved on before it arrived, and TIMS then waits
    /// 30 seconds before asking again. Separately, vanilla only clears a chest's "in use" flag when its
    /// contents change, so a player leaving with a chest open can leave it looking busy indefinitely.
    /// </summary>
    internal sealed class ChestAccess : Feature
    {
        /// <summary>TIMS's own limit for how long it waits on a chest owner (BaseChests.LongestWait).</summary>
        private const float RetryAfter = 2f;

        private static ManualLogSource _log;
        private static ConfigEntry<bool> _debug;
        private static IDictionary _asked;
        private static FieldInfo _when;
        private static FieldInfo _granted;
        private static Func<Container, ZDO> _save;
        private static AccessTools.FieldRef<Container, bool> _inUse;

        /// <summary>Replies still owed for requests we dropped, and when to stop expecting them.</summary>
        private static readonly Dictionary<Container, (int Count, float Until)> Dropped = new Dictionary<Container, (int, float)>();

        public ChestAccess(ManualLogSource log, ConfigEntry<bool> debug)
        {
            _log = log;
            _debug = debug;
        }

        public override string Name => "Chest access fixes";

        public override IEnumerable<PatchTarget> Targets => A.All;

        protected override void Apply(Harmony harmony)
        {
            _asked = (IDictionary)Resolver.Field(A.Asked).GetValue(null);
            _when = Resolver.Field(A.RequestWhen);
            _granted = Resolver.Field(A.RequestGranted);
            _save = AccessTools.MethodDelegate<Func<Container, ZDO>>(Resolver.Method(Patching.Targets.Chests.Save));
            _inUse = AccessTools.FieldRefAccess<Container, bool>(Resolver.Field(A.InUse));

            harmony.Patch(Resolver.Method(A.Ask), prefix: new HarmonyMethod(typeof(ChestAccess), nameof(AskPrefix)));
            harmony.Patch(Resolver.Method(A.CheckForChanges), postfix: new HarmonyMethod(typeof(ChestAccess), nameof(CheckForChangesPostfix)));
            harmony.Patch(Resolver.Method(A.StackResponse),
                prefix: new HarmonyMethod(typeof(ChestAccess), nameof(StackResponsePrefix)) { priority = Priority.First });
        }

        // TIMS's Ask(Container chest) is static, so the chest is argument 0.
        private static void AskPrefix(Container __0)
        {
            if (__0 == null || __0.IsOwner() || !_asked.Contains(__0))
            {
                return;
            }

            // Only drop the old request when TIMS will immediately send a new one. The dropped request may
            // still be answered; StackResponsePrefix makes sure that reply never reaches vanilla's handler,
            // which would stack the whole inventory into the chest.
            var zdo = _save(__0);
            var request = _asked[__0];
            var waited = Time.time - (float)_when.GetValue(request);
            if (zdo == null || !zdo.HasOwner() || _granted.GetValue(request) != null || waited < RetryAfter)
            {
                return;
            }

            _asked.Remove(__0);
            Dropped.TryGetValue(__0, out var owed);
            Dropped[__0] = (owed.Count + 1, Time.time + 30f);
            Log($"No answer from the owner of {__0.name} after {waited:0.0}s; asking again");
        }

        // Runs before TIMS's own prefix. A reply TIMS is still waiting for is left to TIMS; any other reply
        // to a request we dropped is swallowed.
        private static bool StackResponsePrefix(Container __instance)
        {
            if (!Dropped.TryGetValue(__instance, out var owed))
            {
                return true;
            }

            if (Time.time > owed.Until)
            {
                Dropped.Remove(__instance);
                return true;
            }

            if (_asked.Contains(__instance) && _granted.GetValue(_asked[__instance]) == null)
            {
                return true;
            }

            if (owed.Count <= 1)
            {
                Dropped.Remove(__instance);
            }
            else
            {
                Dropped[__instance] = (owed.Count - 1, owed.Until);
            }

            Log($"Ignored a late answer from the owner of {__instance.name}");
            return false;
        }

        private static void CheckForChangesPostfix(Container __instance)
        {
            if (!__instance.IsOwner() || _inUse(__instance))
            {
                return;
            }

            var zdo = _save(__instance);
            if (zdo != null && zdo.GetInt(ZDOVars.s_inUse) == 1)
            {
                zdo.Set(ZDOVars.s_inUse, 0);
                Log($"Cleared a stale 'in use' flag on {__instance.name}");
            }
        }

        private static void Log(string message)
        {
            if (_debug.Value)
            {
                _log.LogInfo(message);
            }
        }
    }
}
