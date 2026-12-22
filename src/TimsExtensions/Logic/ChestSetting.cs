namespace JbMods.TimsExtensions.Logic
{
    /// <summary>
    /// A per-chest switch stored as an int in the chest's ZDO, following TIMS's convention: 0 (missing)
    /// follows the server default, 1 is explicitly on, 2 is explicitly off.
    /// </summary>
    public static class ChestSetting
    {
        public const int FollowDefault = 0;
        public const int On = 1;
        public const int Off = 2;

        public static bool IsOn(int stored, bool serverDefault) => stored == On || (stored != Off && serverDefault);

        /// <summary>The value to store when a player clicks the checkbox.</summary>
        public static int Toggled(int stored, bool serverDefault) => IsOn(stored, serverDefault) ? Off : On;
    }
}
