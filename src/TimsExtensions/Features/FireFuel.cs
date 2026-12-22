using System;
using System.Collections;
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using JbMods.TimsExtensions.Patching;
using UnityEngine;
using F = JbMods.TimsExtensions.Patching.Targets.FireFuel;

namespace JbMods.TimsExtensions.Features
{
    /// <summary>
    /// Pressing E on a fire when you carry no fuel fills it from the base's chests, the same way TIMS's
    /// Shift+E does. Fires that are lit and can be turned off still toggle, and carried fuel is used first,
    /// exactly as in vanilla.
    /// </summary>
    internal sealed class FireFuel : Feature
    {
        private static ConfigEntry<bool> _enabled;
        private static Func<Player, Interactable, Component, ZNetView, IEnumerator> _fill;
        private static AccessTools.FieldRef<Player> _loading;
        private static AccessTools.FieldRef<Interactable> _sentTo;
        private static AccessTools.FieldRef<float> _sentWhen;
        private static AccessTools.FieldRef<ConfigEntry<bool>> _loadFromChests;
        private static Func<Vector3, bool> _wardsAllow;

        public FireFuel(ConfigEntry<bool> enabled)
        {
            _enabled = enabled;
        }

        public override string Name => "Fuel fires from chests";

        public override IEnumerable<PatchTarget> Targets => F.All;

        protected override void Apply(Harmony harmony)
        {
            _fill = AccessTools.MethodDelegate<Func<Player, Interactable, Component, ZNetView, IEnumerator>>(Resolver.Method(F.Fill));
            _loading = AccessTools.StaticFieldRefAccess<Player>(Resolver.Field(F.Loading));
            _sentTo = AccessTools.StaticFieldRefAccess<Interactable>(Resolver.Field(F.SentTo));
            _sentWhen = AccessTools.StaticFieldRefAccess<float>(Resolver.Field(F.SentWhen));
            _loadFromChests = AccessTools.StaticFieldRefAccess<ConfigEntry<bool>>(Resolver.Field(F.LoadFromChests));
            _wardsAllow = AccessTools.MethodDelegate<Func<Vector3, bool>>(Resolver.Method(F.WardsAllow));
            harmony.Patch(
                AccessTools.DeclaredMethod(typeof(Fireplace), nameof(Fireplace.Interact)),
                prefix: new HarmonyMethod(typeof(FireFuel), nameof(InteractPrefix)));
        }

        private static bool InteractPrefix(Fireplace __instance, Humanoid user, bool hold, bool alt, ref bool __result)
        {
            if (hold || alt || !_enabled.Value || !_loadFromChests().Value || !(user is Player player) || player != Player.m_localPlayer)
            {
                return true;
            }

            var view = __instance.GetComponent<ZNetView>();
            if (view == null || !view.IsValid() || !__instance.m_canRefill || __instance.m_infiniteFuel || _loading() == player)
            {
                return true;
            }

            // TIMS's own guard: just after filling a fire someone else owns, our copy of its fuel is stale.
            if (ReferenceEquals(_sentTo(), __instance) && Time.time - _sentWhen() < 2f)
            {
                return true;
            }

            var fuel = view.GetZDO().GetFloat(ZDOVars.s_fuel);
            var fuelName = __instance.m_fuelItem?.m_itemData.m_shared.m_name;
            if ((__instance.m_canTurnOff && fuel > 0f)
                || Mathf.CeilToInt(fuel) >= __instance.m_maxFuel
                || fuelName == null
                || player.GetInventory().HaveItem(fuelName)
                || !_wardsAllow(__instance.transform.position))
            {
                return true;
            }

            player.StartCoroutine(_fill(player, __instance, __instance, view));
            __result = true;
            return false;
        }
    }
}
