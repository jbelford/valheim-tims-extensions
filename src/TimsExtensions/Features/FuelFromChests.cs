using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using JbMods.TimsExtensions.Patching;
using UnityEngine;
using F = JbMods.TimsExtensions.Patching.Targets.Fuel;

namespace JbMods.TimsExtensions.Features
{
    /// <summary>
    /// Pressing E on anything's fuel input (fires, torches, braziers, oven fuel, smelter and blast furnace
    /// fuel, shield generators) when you carry none of its fuel fills that input from the base's chests, the
    /// same way TIMS's Shift+E does. Carried fuel is still used first, and lit fires that can be switched off
    /// still switch off.
    /// </summary>
    internal sealed class FuelFromChests : Feature
    {
        private static ConfigEntry<bool> _enabled;
        private static Func<Player, Interactable, Component, ZNetView, IEnumerator> _fill;
        private static Func<Component, ZNetView> _viewOf;
        private static Func<Vector3, bool> _wardsAllow;
        private static AccessTools.FieldRef<Player> _loading;
        private static AccessTools.FieldRef<Interactable> _sentTo;
        private static AccessTools.FieldRef<float> _sentWhen;
        private static AccessTools.FieldRef<ConfigEntry<bool>> _loadFromChests;
        private static MethodInfo _stationOf;
        private static MethodInfo _feedAt;
        private static MethodInfo _choose;
        private static FieldInfo _room;
        private static Type _chestList;

        public FuelFromChests(ConfigEntry<bool> enabled)
        {
            _enabled = enabled;
        }

        public override string Name => "Fuel from chests";

        public override IEnumerable<PatchTarget> Targets => F.All;

        protected override void Apply(Harmony harmony)
        {
            _fill = AccessTools.MethodDelegate<Func<Player, Interactable, Component, ZNetView, IEnumerator>>(Resolver.Method(F.Fill));
            _viewOf = AccessTools.MethodDelegate<Func<Component, ZNetView>>(Resolver.Method(F.ViewOf));
            _wardsAllow = AccessTools.MethodDelegate<Func<Vector3, bool>>(Resolver.Method(F.WardsAllow));
            _loading = AccessTools.StaticFieldRefAccess<Player>(Resolver.Field(F.Loading));
            _sentTo = AccessTools.StaticFieldRefAccess<Interactable>(Resolver.Field(F.SentTo));
            _sentWhen = AccessTools.StaticFieldRefAccess<float>(Resolver.Field(F.SentWhen));
            _loadFromChests = AccessTools.StaticFieldRefAccess<ConfigEntry<bool>>(Resolver.Field(F.LoadFromChests));
            _stationOf = Resolver.Method(F.StationOf);
            _feedAt = Resolver.Method(F.FeedAt);
            _choose = Resolver.Method(F.Choose);
            _room = Resolver.Field(F.FeedRoom);
            _chestList = typeof(List<>).MakeGenericType(Resolver.Type(Patching.Targets.Tims, F.BaseChestType));

            harmony.Patch(Resolver.Method(F.Interact), prefix: new HarmonyMethod(typeof(FuelFromChests), nameof(InteractPrefix)));
        }

        private static bool InteractPrefix(Player __instance, GameObject go, bool hold, bool alt)
        {
            if (hold || alt || go == null || !_enabled.Value || !_loadFromChests().Value
                || __instance != Player.m_localPlayer || __instance.InAttack() || __instance.InDodge())
            {
                return true;
            }

            var target = go.GetComponentInParent<Interactable>();
            if (target == null || !IsFuelInput(target))
            {
                return true;
            }

            var station = (Component)_stationOf.Invoke(null, new object[] { target });
            var view = station != null ? _viewOf(station) : null;
            if (view == null
                || _loading() == __instance
                // TIMS's own guard: right after filling a station someone else owns, our copy of it is stale.
                || (ReferenceEquals(_sentTo(), target) && Time.time - _sentWhen() < 2f)
                || !_wardsAllow(station.transform.position)
                || (target is Fireplace fire && fire.m_canTurnOff && view.GetZDO().GetFloat(ZDOVars.s_fuel) > 0f))
            {
                return true;
            }

            var feed = _feedAt.Invoke(null, new object[] { target, station, view.GetZDO() });
            if (feed == null || (int)_room.GetValue(feed) <= 0)
            {
                return true;
            }

            // Anything usable in the player's own inventory: leave it to vanilla, which uses that first.
            var carried = (ICollection)_choose.Invoke(null, new[] { __instance.GetInventory(), feed, Activator.CreateInstance(_chestList) });
            if (carried.Count > 0)
            {
                return true;
            }

            __instance.StartCoroutine(_fill(__instance, target, station, view));
            return false;
        }

        private static bool IsFuelInput(Interactable target)
        {
            if (target is Fireplace fireplace)
            {
                return fireplace.m_canRefill && !fireplace.m_infiniteFuel;
            }

            if (!(target is Switch input))
            {
                return false;
            }

            var smelter = input.GetComponentInParent<Smelter>();
            if (smelter != null)
            {
                return input == smelter.m_addWoodSwitch;
            }

            var cooking = input.GetComponentInParent<CookingStation>();
            if (cooking != null)
            {
                return input == cooking.m_addFuelSwitch;
            }

            var shield = input.GetComponentInParent<ShieldGenerator>();
            return shield != null && input == shield.m_addFuelSwitch;
        }
    }
}
