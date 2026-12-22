using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using JbMods.TimsExtensions.Patching;
using UnityEngine;
using F = JbMods.TimsExtensions.Patching.Targets.LoadWithE;

namespace JbMods.TimsExtensions.Features
{
    /// <summary>
    /// Pressing E on any station input TIMS can load (fuel, ore, food, mead bases, ammo) when you carry nothing
    /// that fits adds one item from the base's chests, like vanilla E does from the inventory. It reuses TIMS's
    /// Shift+E fill with the room capped at one, so chest access and messages behave as in TIMS. Whatever
    /// vanilla E would do first (use carried items, take finished food, tap a fermenter, switch a lit fire off,
    /// complain about a missing fire or roof) still happens.
    /// </summary>
    internal sealed class LoadWithE : Feature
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

        /// <summary>The input an E press is filling with one piece, until the fill ends (or as a fallback, times out).</summary>
        private static Interactable _single;
        private static float _singleUntil;

        private static Func<Fermenter, bool> _isSheltered;
        private static Func<CookingStation, bool> _haveDoneItem;
        private static Func<CookingStation, bool> _isFireLit;

        public LoadWithE(ConfigEntry<bool> enabled)
        {
            _enabled = enabled;
        }

        public override string Name => "Load from chests with E";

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
            _isSheltered = AccessTools.MethodDelegate<Func<Fermenter, bool>>(Resolver.Method(F.IsSheltered));
            _haveDoneItem = AccessTools.MethodDelegate<Func<CookingStation, bool>>(Resolver.Method(F.HaveDoneItem));
            _isFireLit = AccessTools.MethodDelegate<Func<CookingStation, bool>>(Resolver.Method(F.IsFireLit));
            _chestList = typeof(List<>).MakeGenericType(Resolver.Type(Patching.Targets.Tims, F.BaseChestType));

            harmony.Patch(Resolver.Method(F.Interact), prefix: new HarmonyMethod(typeof(LoadWithE), nameof(InteractPrefix)));
            harmony.Patch(_feedAt, postfix: new HarmonyMethod(typeof(LoadWithE), nameof(FeedAtPostfix)));
        }

        private static bool InteractPrefix(Player __instance, GameObject go, bool hold, bool alt)
        {
            // The frames after the first of an E press arrive as "hold"; while our fill runs they would reach
            // vanilla, which says "out of wood" because the item is still on its way from the chest.
            if (hold && !alt && _single != null && Time.time <= _singleUntil && __instance == Player.m_localPlayer)
            {
                return false;
            }

            if (hold || alt || go == null || !_enabled.Value || !_loadFromChests().Value
                || __instance != Player.m_localPlayer || __instance.InAttack() || __instance.InDodge())
            {
                return true;
            }

            var target = go.GetComponentInParent<Interactable>();
            var station = target != null ? (Component)_stationOf.Invoke(null, new object[] { target }) : null;
            var view = station != null ? _viewOf(station) : null;
            if (view == null || VanillaActsFirst(target, station, view)
                || _loading() == __instance
                // TIMS's own guard: right after filling a station someone else owns, our copy of it is stale.
                || (ReferenceEquals(_sentTo(), target) && Time.time - _sentWhen() < 2f)
                || !_wardsAllow(station.transform.position))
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

            _single = target;
            _singleUntil = Time.time + 5f;
            __instance.StartCoroutine(AddOne(_fill(__instance, target, station, view)));
            return false;
        }

        private static IEnumerator AddOne(IEnumerator fill)
        {
            try
            {
                while (fill.MoveNext())
                {
                    yield return fill.Current;
                }
            }
            finally
            {
                _single = null;
            }
        }

        // TIMS's StationLoader.FeedAt(Interactable, Component, ZDO); Feed is private, so it comes in as object.
        private static void FeedAtPostfix(Interactable __0, object __result)
        {
            if (__result == null || _single == null || !ReferenceEquals(__0, _single) || Time.time > _singleUntil)
            {
                return;
            }

            if ((int)_room.GetValue(__result) > 1)
            {
                _room.SetValue(__result, 1);
            }
        }

        /// <summary>Cases where vanilla E does something other than "add an item from the inventory".</summary>
        private static bool VanillaActsFirst(Interactable target, Component station, ZNetView view)
        {
            switch (station)
            {
                case Fireplace fire:
                    return !fire.m_canRefill || fire.m_infiniteFuel || (fire.m_canTurnOff && view.GetZDO().GetFloat(ZDOVars.s_fuel) > 0f);
                case CookingStation cooking when !ReferenceEquals(target, cooking.m_addFuelSwitch):
                    return _haveDoneItem(cooking) || (cooking.m_requireFire && !_isFireLit(cooking));
                case Fermenter barrel:
                    return !_isSheltered(barrel);
                default:
                    return false;
            }
        }
    }
}
