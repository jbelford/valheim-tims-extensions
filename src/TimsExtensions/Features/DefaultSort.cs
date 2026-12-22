using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using JbMods.TimsExtensions.Patching;
using S = JbMods.TimsExtensions.Patching.Targets.DefaultSort;

namespace JbMods.TimsExtensions.Features
{
    /// <summary>
    /// Gives player-built, stationary chests that nobody has set a "Keep sorted by" for a server-wide default.
    /// Once a player picks a sort in Chest Settings (even "Nothing"), the chest keeps that choice. Tombstones,
    /// carts, ships and world chests are never sorted unless a player asks for it.
    /// </summary>
    internal sealed class DefaultSort : Feature
    {
        private const string ChosenKey = "TIMSX_sortChosen";

        private static ConfigEntry<string> _default;
        private static Type _sortBy;
        private static string _sortKey;
        private static Func<Container, ZDO> _save;
        private static Func<Container, bool> _travels;
        private static string _parsedName;
        private static object _parsed;

        public DefaultSort(ConfigEntry<string> defaultSort)
        {
            _default = defaultSort;
        }

        public override string Name => "Default chest sort";

        public override IEnumerable<PatchTarget> Targets => S.All();

        protected override void Apply(Harmony harmony)
        {
            _sortBy = Resolver.Type(Patching.Targets.Tims, S.SortByType);
            _sortKey = (string)Resolver.Field(S.ByKey).GetRawConstantValue();
            _save = AccessTools.MethodDelegate<Func<Container, ZDO>>(Resolver.Method(Patching.Targets.Chests.Save));
            _travels = AccessTools.MethodDelegate<Func<Container, bool>>(Resolver.Method(Patching.Targets.Chests.Travels));
            harmony.Patch(Resolver.Method(S.Get), postfix: new HarmonyMethod(typeof(DefaultSort), nameof(GetPostfix)));
            harmony.Patch(Resolver.Method(S.Set), postfix: new HarmonyMethod(typeof(DefaultSort), nameof(SetPostfix)));
            harmony.Patch(Resolver.Method(Patching.Targets.Chests.CopySettings), postfix: new HarmonyMethod(typeof(DefaultSort), nameof(CopySettingsPostfix)));
        }

        // SortBy is TIMS's private enum, so Harmony hands the result over boxed.
        private static void GetPostfix(ZDO __0, ref object __result)
        {
            if (Convert.ToInt32(__result) == 0 && __0 != null && !__0.GetBool(ChosenKey) && IsBaseChest(__0))
            {
                __result = DefaultValue();
            }
        }

        private static bool IsBaseChest(ZDO zdo)
        {
            var view = ZNetScene.instance?.FindInstance(zdo);
            var chest = view != null ? view.GetComponentInChildren<Container>() : null;
            var piece = view != null ? view.GetComponent<Piece>() : null;
            return chest != null && piece != null && piece.IsPlacedByPlayer() && !_travels(chest);
        }

        // Packing List copies TIMS's keys but not ours, and stores the source's effective sort as a choice.
        private static void CopySettingsPostfix(Container __0, Container __1)
        {
            var from = _save(__0);
            var into = _save(__1);
            if (from == null || into == null)
            {
                return;
            }

            var chosen = from.GetBool(ChosenKey);
            into.Set(ChosenKey, chosen);
            if (!chosen)
            {
                into.Set(_sortKey, 0);
            }
        }

        private static object DefaultValue()
        {
            if (_parsedName != _default.Value)
            {
                _parsed = Enum.Parse(_sortBy, _default.Value);
                _parsedName = _default.Value;
            }

            return _parsed;
        }

        private static void SetPostfix(ZDO __1)
        {
            __1?.Set(ChosenKey, true);
        }
    }
}
