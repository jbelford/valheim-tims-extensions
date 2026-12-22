using System.Collections.Generic;

namespace JbMods.TimsExtensions.Patching
{
    /// <summary>Every external member the plugin patches or reads by name. Binding tests check all of them.</summary>
    public static class Targets
    {
        public const string Tims = "TIMS";

        private const string Tray = "DwarfHavenGames.TIMS.Tray";
        private const string Follower = Tray + "+Follower";

        public static class HotbarFollower
        {
            public static readonly PatchTarget LateUpdate = new PatchTarget(Tims, Follower, "LateUpdate");
            public static readonly PatchTarget Unmoved = new PatchTarget(Tims, Follower, "_unmoved", TargetKind.Field);
            public static readonly PatchTarget Placed = new PatchTarget(Tims, Follower, "_placed", TargetKind.Field);
            public static readonly PatchTarget PlayerPanel = new PatchTarget(Tims, Tray, "_player", TargetKind.Field);
            public static readonly PatchTarget Moved = new PatchTarget(Tims, Tray, "Moved");

            public static readonly IReadOnlyList<PatchTarget> All = new[] { LateUpdate, Unmoved, Placed, PlayerPanel, Moved };
        }

        public static IEnumerable<PatchTarget> All()
        {
            foreach (var target in HotbarFollower.All)
            {
                yield return target;
            }
        }
    }
}
