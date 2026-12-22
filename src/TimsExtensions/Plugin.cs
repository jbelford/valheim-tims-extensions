using BepInEx;
using BepInEx.Configuration;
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
            var restrictByDefault = Config.Bind("Chests", "Refuse other items by default", true, AdminOnly(
                "Chests refuse items outside their ticked categories when you put items in by hand or with Place stacks. " +
                "Each chest can override this with the Refuse other items box in Chest Settings. Quick Sort always uses the categories."));
            var defaultSort = Config.Bind("Chests", "Default keep sorted by", "Nothing", AdminOnly(
                "How chests are kept sorted until a player picks something in Chest Settings.",
                new AcceptableValueList<string>(Targets.DefaultSort.Choices)));

            var fuelFires = Config.Bind("Chests", "Fuel fires from chests", true, AdminOnly(
                "Pressing E on a fire when you carry no fuel fills it from the base's chests, like TIMS's Shift+E. " +
                "Needs TIMS's Load From Chests to be on."));

            var harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);
            Feature[] features =
            {
                fixHotbars.Value ? new HotbarFollowerFix(Logger, debug) : null,
                new CategoryRestriction(restrictByDefault),
                new DefaultSort(defaultSort),
                new FireFuel(fuelFires),
            };

            foreach (var feature in features)
            {
                feature?.TryApply(harmony, Logger);
            }
        }

        /// <summary>Set by the server (and its admins) and synced to every player by Jotunn.</summary>
        private static ConfigDescription AdminOnly(string description, AcceptableValueBase acceptable = null) =>
            new ConfigDescription(description, acceptable, new ConfigurationManagerAttributes { IsAdminOnly = true });
    }
}
