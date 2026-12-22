namespace JbMods.TimsExtensions.Patching
{
    public enum TargetKind
    {
        Method,
        Field,
    }

    /// <summary>
    /// A member of the game or TIMS that a feature depends on, described by name only so it can be
    /// resolved at runtime (Harmony) and checked offline against the pinned assemblies (tests).
    /// </summary>
    public sealed class PatchTarget
    {
        public PatchTarget(string assembly, string type, string member, TargetKind kind = TargetKind.Method, params string[] parameters)
        {
            Assembly = assembly;
            Type = type;
            Member = member;
            Kind = kind;
            Parameters = parameters;
        }

        /// <summary>Assembly simple name, e.g. "TIMS" or "assembly_valheim".</summary>
        public string Assembly { get; }

        /// <summary>Full type name; nested types use '+', e.g. "DwarfHavenGames.TIMS.Tray+Follower".</summary>
        public string Type { get; }

        public string Member { get; }

        public TargetKind Kind { get; }

        /// <summary>Full parameter type names for methods; empty means no parameters.</summary>
        public string[] Parameters { get; }

        public override string ToString() =>
            Kind == TargetKind.Method
                ? $"{Assembly}:{Type}.{Member}({string.Join(", ", Parameters)})"
                : $"{Assembly}:{Type}.{Member}";
    }
}
