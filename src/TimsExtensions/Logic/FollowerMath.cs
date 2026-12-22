using System;

namespace JbMods.TimsExtensions.Logic
{
    /// <summary>
    /// TIMS shifts every hotkey bar while the inventory is open and re-reads the bar's position each frame
    /// to notice other mods moving it. It treats any difference from the position it set as a move by
    /// someone else, so float round-off feeds its own shift back into the bar's resting position and the
    /// bar walks off the screen. Small differences are therefore ignored.
    /// </summary>
    public static class FollowerMath
    {
        /// <summary>Share of TIMS's shift that a difference must exceed to count as a real move.</summary>
        public const float ToleranceShare = 0.1f;

        /// <summary>World-space floor for the tolerance when the shift size is unknown.</summary>
        public const float MinimumTolerance = 0.001f;

        public static float Tolerance(float shiftLength) => Math.Max(MinimumTolerance, Math.Abs(shiftLength) * ToleranceShare);

        /// <summary>Whether the bar is far enough from where TIMS last put it that something else moved it.</summary>
        public static bool MovedByOthers(float dx, float dy, float dz, float shiftLength)
        {
            var tolerance = Tolerance(shiftLength);
            return dx * dx + dy * dy + dz * dz > tolerance * tolerance;
        }
    }
}
