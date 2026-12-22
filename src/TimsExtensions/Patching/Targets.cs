using System.Collections.Generic;

namespace JbMods.TimsExtensions.Patching
{
    /// <summary>Every external member the plugin patches or reads by name. Binding tests check all of them.</summary>
    public static class Targets
    {
        public const string Tims = "TIMS";

        private const string Ns = "DwarfHavenGames.TIMS.";
        private const string Tray = Ns + "Tray";
        private const string Follower = Tray + "+Follower";
        private const string ChestRules = Ns + "ChestRules";
        private const string StackAll = ChestRules + "+Inventory_StackAll";
        private const string ChestSettings = Ns + "ChestSettings";
        private const string AutoSort = Ns + "AutoSort";
        private const string SortBy = Ns + "SortBy";

        private const string Container = "Container";
        private const string Inventory = "Inventory";
        private const string Zdo = "ZDO";

        public static class HotbarFollower
        {
            public static readonly PatchTarget LateUpdate = new PatchTarget(Tims, Follower, "LateUpdate");
            public static readonly PatchTarget Unmoved = new PatchTarget(Tims, Follower, "_unmoved", TargetKind.Field);
            public static readonly PatchTarget Placed = new PatchTarget(Tims, Follower, "_placed", TargetKind.Field);
            public static readonly PatchTarget PlayerPanel = new PatchTarget(Tims, Tray, "_player", TargetKind.Field);
            public static readonly PatchTarget Moved = new PatchTarget(Tims, Tray, "Moved");

            public static readonly IReadOnlyList<PatchTarget> All = new[] { LateUpdate, Unmoved, Placed, PlayerPanel, Moved };
        }

        /// <summary>TIMS internals shared by the chest features.</summary>
        public static class Chests
        {
            public static readonly PatchTarget Save = new PatchTarget(Tims, ChestRules, "Save", TargetKind.Method, Container);
            public static readonly PatchTarget ChestOf = new PatchTarget(Tims, ChestRules, "ChestOf", TargetKind.Method, Inventory);
            public static readonly PatchTarget CheckBox = new PatchTarget(Tims, Ns + "Ui", "CheckBox", TargetKind.Method,
                "UnityEngine.Transform", "System.String", "UnityEngine.Vector2", "System.Single", "System.Single", "System.Action");
            public static readonly PatchTarget SettingsCreate = new PatchTarget(Tims, ChestSettings, "Create", TargetKind.Method,
                "UnityEngine.Transform", "System.Single", "System.Single", "System.Single");
            public static readonly PatchTarget SettingsOpen = new PatchTarget(Tims, ChestSettings, "Open", TargetKind.Method, Container, Zdo);
            public static readonly PatchTarget SettingsUses = new PatchTarget(Tims, ChestSettings, "_uses", TargetKind.Field);
            public static readonly PatchTarget CopySettings = new PatchTarget(Tims, Ns + "PackingList", "CopySettings", TargetKind.Method, Container, Container);
            public static readonly PatchTarget Travels = new PatchTarget(Tims, Ns + "BaseChests", "Travels", TargetKind.Method, Container);
        }

        public static class Restriction
        {
            public static readonly PatchTarget Accepts = new PatchTarget(Tims, ChestRules, "Accepts", TargetKind.Method, Container, "ItemDrop+ItemData");
            public static readonly PatchTarget StackAllPrefix = new PatchTarget(Tims, StackAll, "Prefix", TargetKind.Method, Inventory);
            public static readonly PatchTarget StackAllInto = new PatchTarget(Tims, StackAll, "Into", TargetKind.Field);

            public static readonly IReadOnlyList<PatchTarget> All = new[]
            {
                Accepts, StackAllPrefix, StackAllInto,
                Chests.Save, Chests.ChestOf, Chests.CheckBox, Chests.SettingsCreate, Chests.SettingsOpen, Chests.SettingsUses,
                Chests.CopySettings,
            };
        }

        public static class DefaultSort
        {
            public const string SortByType = SortBy;

            /// <summary>Names offered in the config; each must exist in TIMS's SortBy enum.</summary>
            public static readonly string[] Choices = { "Nothing", "Name", "Type", "Weight", "Quantity", "Value" };

            public static readonly PatchTarget Get = new PatchTarget(Tims, AutoSort, "Get", TargetKind.Method, Zdo);
            public static readonly PatchTarget Set = new PatchTarget(Tims, AutoSort, "Set", TargetKind.Method, Container, Zdo, SortBy, "System.Boolean");
            public static readonly PatchTarget ByKey = new PatchTarget(Tims, AutoSort, "ByKey", TargetKind.Field);

            public static IEnumerable<PatchTarget> All()
            {
                yield return Get;
                yield return Set;
                yield return ByKey;
                yield return Chests.CopySettings;
                yield return Chests.Travels;
                foreach (var choice in Choices)
                {
                    yield return new PatchTarget(Tims, SortBy, choice, TargetKind.Field);
                }
            }
        }

        public static class ChestAccess
        {
            private const string BaseChests = Ns + "BaseChests";
            private const string Valheim = "assembly_valheim";

            public static readonly PatchTarget Ask = new PatchTarget(Tims, BaseChests, "Ask", TargetKind.Method, Container);
            public static readonly PatchTarget Asked = new PatchTarget(Tims, BaseChests, "Asked", TargetKind.Field);
            public static readonly PatchTarget RequestWhen = new PatchTarget(Tims, BaseChests + "+Request", "When", TargetKind.Field);
            public static readonly PatchTarget RequestGranted = new PatchTarget(Tims, BaseChests + "+Request", "Granted", TargetKind.Field);
            public static readonly PatchTarget CheckForChanges = new PatchTarget(Valheim, Container, "CheckForChanges");
            public static readonly PatchTarget InUse = new PatchTarget(Valheim, Container, "m_inUse", TargetKind.Field);
            public static readonly PatchTarget StackResponse = new PatchTarget(Valheim, Container, "RPC_StackResponse", TargetKind.Method,
                "System.Int64", "System.Boolean");

            public static readonly IReadOnlyList<PatchTarget> All = new[]
            {
                Ask, Asked, RequestWhen, RequestGranted, CheckForChanges, InUse, StackResponse, Chests.Save,
            };
        }

        public static class LoadWithE
        {
            private const string StationLoader = Ns + "StationLoader";

            public static readonly PatchTarget Interact = new PatchTarget("assembly_valheim", "Player", "Interact", TargetKind.Method,
                "UnityEngine.GameObject", "System.Boolean", "System.Boolean");
            public static readonly PatchTarget Fill = new PatchTarget(Tims, StationLoader, "Fill", TargetKind.Method,
                "Player", "Interactable", "UnityEngine.Component", "ZNetView");
            public static readonly PatchTarget StationOf = new PatchTarget(Tims, StationLoader, "StationOf", TargetKind.Method, "Interactable");
            public static readonly PatchTarget FeedAt = new PatchTarget(Tims, StationLoader, "FeedAt", TargetKind.Method,
                "Interactable", "UnityEngine.Component", Zdo);
            public static readonly PatchTarget Choose = PatchTarget.OnlyMethod(Tims, StationLoader, "Choose");
            public static readonly PatchTarget FeedRoom = new PatchTarget(Tims, StationLoader + "+Feed", "Room", TargetKind.Field);
            public static readonly PatchTarget Loading = new PatchTarget(Tims, StationLoader, "_loading", TargetKind.Field);
            public static readonly PatchTarget SentTo = new PatchTarget(Tims, StationLoader, "_sentTo", TargetKind.Field);
            public static readonly PatchTarget SentWhen = new PatchTarget(Tims, StationLoader, "_sentWhen", TargetKind.Field);
            public static readonly PatchTarget ViewOf = new PatchTarget(Tims, Ns + "Stations", "ViewOf", TargetKind.Method, "UnityEngine.Component");
            public static readonly PatchTarget LoadFromChests = new PatchTarget(Tims, Ns + "TimsPlugin", "LoadFromChests", TargetKind.Field);
            public static readonly PatchTarget WardsAllow = new PatchTarget(Tims, Ns + "Wards", "Allow", TargetKind.Method, "UnityEngine.Vector3");

            public static readonly PatchTarget IsSheltered = new PatchTarget(Tims, StationLoader, "IsSheltered", TargetKind.Method, "Fermenter");
            public static readonly PatchTarget HaveDoneItem = new PatchTarget("assembly_valheim", "CookingStation", "HaveDoneItem");
            public static readonly PatchTarget IsFireLit = new PatchTarget("assembly_valheim", "CookingStation", "IsFireLit");

            public const string BaseChestType = Ns + "BaseChest";

            public static readonly IReadOnlyList<PatchTarget> All = new[]
            {
                Interact, Fill, StationOf, FeedAt, Choose, FeedRoom, Loading, SentTo, SentWhen, ViewOf, LoadFromChests, WardsAllow,
                IsSheltered, HaveDoneItem, IsFireLit,
            };
        }

        /// <summary>Every target once, even when several features share it.</summary>
        public static IEnumerable<PatchTarget> All()
        {
            var seen = new HashSet<string>();
            var groups = new IEnumerable<PatchTarget>[]
            {
                HotbarFollower.All, ChestAccess.All, Restriction.All, DefaultSort.All(), LoadWithE.All,
            };
            foreach (var group in groups)
            {
                foreach (var target in group)
                {
                    if (seen.Add(target.ToString()))
                    {
                        yield return target;
                    }
                }
            }
        }
    }
}
