using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;
using HarmonyLib;

namespace JbMods.TimsExtensions.Patching
{
    /// <summary>
    /// One independently switchable fix or feature. If TIMS or the game changes so that any of its
    /// targets is missing, only this feature is skipped and a warning is logged.
    /// </summary>
    internal abstract class Feature
    {
        public abstract string Name { get; }

        public abstract IEnumerable<PatchTarget> Targets { get; }

        protected abstract void Apply(Harmony harmony);

        public bool TryApply(Harmony harmony, ManualLogSource log)
        {
            var missing = Targets.Where(t => Resolver.Member(t) == null).ToList();
            if (missing.Count > 0)
            {
                log.LogWarning($"{Name} is off: this TIMS or Valheim version is missing {string.Join("; ", missing)}");
                return false;
            }

            try
            {
                Apply(harmony);
                log.LogInfo($"{Name} is on");
                return true;
            }
            catch (Exception e)
            {
                log.LogError($"{Name} failed to start and is off: {e}");
                return false;
            }
        }
    }
}
