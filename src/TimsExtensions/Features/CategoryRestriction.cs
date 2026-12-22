using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using JbMods.TimsExtensions.Logic;
using JbMods.TimsExtensions.Patching;
using UnityEngine;
using UnityEngine.UI;
using R = JbMods.TimsExtensions.Patching.Targets.Restriction;
using C = JbMods.TimsExtensions.Patching.Targets.Chests;

namespace JbMods.TimsExtensions.Features
{
    /// <summary>
    /// Makes TIMS's "this chest only accepts its ticked categories" rule optional for putting items in by
    /// hand and with Place stacks. A server-wide default decides, and each chest can override it with a
    /// "Refuse other items" box in Chest Settings. Quick Sort and Auto Pickup still use the categories.
    /// </summary>
    internal sealed class CategoryRestriction : Feature
    {
        private const string Key = "TIMSX_restrict";

        private static ConfigEntry<bool> _restrictByDefault;
        private static Func<Container, ZDO> _save;
        private static Func<Inventory, Container> _chestOf;
        private static AccessTools.FieldRef<Inventory> _stackingInto;
        private static Func<Transform, string, Vector2, float, float, Action, Image> _checkBox;
        private static AccessTools.FieldRef<object, RectTransform> _uses;

        private static Image _box;
        private static ZDO _shown;

        public CategoryRestriction(ConfigEntry<bool> restrictByDefault)
        {
            _restrictByDefault = restrictByDefault;
        }

        public override string Name => "Optional category restriction";

        public override IEnumerable<PatchTarget> Targets => R.All;

        protected override void Apply(Harmony harmony)
        {
            _save = AccessTools.MethodDelegate<Func<Container, ZDO>>(Resolver.Method(C.Save));
            _chestOf = AccessTools.MethodDelegate<Func<Inventory, Container>>(Resolver.Method(C.ChestOf));
            _stackingInto = AccessTools.StaticFieldRefAccess<Inventory>(Resolver.Field(R.StackAllInto));
            _checkBox = AccessTools.MethodDelegate<Func<Transform, string, Vector2, float, float, Action, Image>>(Resolver.Method(C.CheckBox));
            _uses = AccessTools.FieldRefAccess<object, RectTransform>(Resolver.Field(C.SettingsUses));

            harmony.Patch(Resolver.Method(R.Accepts), postfix: Hook(nameof(AcceptsPostfix)));
            harmony.Patch(Resolver.Method(R.StackAllPrefix), postfix: Hook(nameof(StackAllPostfix)));
            harmony.Patch(Resolver.Method(C.SettingsCreate), postfix: Hook(nameof(SettingsCreatePostfix)));
            harmony.Patch(Resolver.Method(C.SettingsOpen), postfix: Hook(nameof(SettingsOpenPostfix)));
            harmony.Patch(Resolver.Method(C.CopySettings), postfix: Hook(nameof(CopySettingsPostfix)));
        }

        private static HarmonyMethod Hook(string name) => new HarmonyMethod(typeof(CategoryRestriction), name);

        private static bool Restricts(ZDO zdo) =>
            zdo == null || ChestSetting.IsOn(zdo.GetInt(Key, ChestSetting.FollowDefault), _restrictByDefault.Value);

        // Patched methods are static, so their arguments are taken by position (__0) rather than by name.
        private static void AcceptsPostfix(Container __0, ref bool __result)
        {
            if (!__result && __0 != null && !Restricts(_save(__0)))
            {
                __result = true;
            }
        }

        private static void StackAllPostfix(Inventory __0)
        {
            var chest = _chestOf(__0);
            if (chest != null && !Restricts(_save(chest)))
            {
                _stackingInto() = null;
            }
        }

        private static void SettingsCreatePostfix(object __result, float __3)
        {
            // The free slot after "Auto Pickup / Auto Refill / ... / Auto Void" in TIMS's 3-column grid.
            _box = _checkBox(_uses(__result), "Refuse other items", new Vector2(__3 + 430f, -68f), 280f, 28f, Toggle);
        }

        private static void SettingsOpenPostfix(ZDO __1)
        {
            _shown = __1;
            Show();
        }

        // Packing List moves a chest's settings; carry ours along.
        private static void CopySettingsPostfix(Container __0, Container __1)
        {
            var from = _save(__0);
            var into = _save(__1);
            if (from != null && into != null)
            {
                into.Set(Key, from.GetInt(Key, ChestSetting.FollowDefault));
            }
        }

        private static void Toggle()
        {
            if (_shown == null)
            {
                return;
            }

            _shown.Set(Key, ChestSetting.Toggled(_shown.GetInt(Key, ChestSetting.FollowDefault), _restrictByDefault.Value));
            Show();
        }

        private static void Show()
        {
            if (_box != null)
            {
                _box.enabled = Restricts(_shown);
            }
        }
    }
}
