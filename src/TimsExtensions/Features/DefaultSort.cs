using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using JbMods.TimsExtensions.Patching;
using S = JbMods.TimsExtensions.Patching.Targets.DefaultSort;

namespace JbMods.TimsExtensions.Features
{
    /// <summary>
    /// Gives chests that nobody has set a "Keep sorted by" for a server-wide default. Once a player picks a
    /// sort in Chest Settings (even "Nothing"), the chest keeps that choice.
    /// </summary>
    internal sealed class DefaultSort : Feature
    {
        private const string ChosenKey = "TIMSX_sortChosen";

        private static ConfigEntry<string> _default;
        private static Type _sortBy;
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
            harmony.Patch(Resolver.Method(S.Get), postfix: new HarmonyMethod(typeof(DefaultSort), nameof(GetPostfix)));
            harmony.Patch(Resolver.Method(S.Set), postfix: new HarmonyMethod(typeof(DefaultSort), nameof(SetPostfix)));
        }

        // SortBy is TIMS's private enum, so Harmony hands the result over boxed.
        private static void GetPostfix(ZDO __0, ref object __result)
        {
            if (Convert.ToInt32(__result) == 0 && __0 != null && !__0.GetBool(ChosenKey))
            {
                __result = DefaultValue();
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
