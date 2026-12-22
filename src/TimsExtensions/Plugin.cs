using BepInEx;
using HarmonyLib;
using JbMods.TimsExtensions.Features;
using JbMods.TimsExtensions.Patching;
using Jotunn.Utils;

namespace JbMods.TimsExtensions
{
    [BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
    [BepInDependency(TimsGuid, BepInDependency.DependencyFlags.HardDependency)]
    [BepInDependency(Jotunn.Main.ModGuid)]
    [NetworkCompatibility(CompatibilityLevel.VersionCheckOnly, VersionStrictness.Minor)]
    public class Plugin : BaseUnityPlugin
    {
        public const string TimsGuid = "dwarfhavengames.tims";

        private void Awake()
        {
            var debug = Config.Bind("Debug", "Log hotbar moves", false,
                "Log when a hotkey bar is moved by something other than TIMS (helps diagnose hotbar position bugs).");
            var fixHotbars = Config.Bind("Fixes", "Hotbar position fix", true,
                "Stop TIMS from pushing hotkey bars, such as the ExtraSlots quick slots, off the screen when a chest is opened.");

            var harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);
            Feature[] features =
            {
                fixHotbars.Value ? new HotbarFollowerFix(Logger, debug) : null,
            };

            foreach (var feature in features)
            {
                feature?.TryApply(harmony, Logger);
            }
        }
    }
}
