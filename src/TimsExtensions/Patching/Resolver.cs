using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace JbMods.TimsExtensions.Patching
{
    internal static class Resolver
    {
        public static Type Type(PatchTarget target) => Type(target.Assembly, target.Type);

        public static Type Type(string assembly, string type) =>
            AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(a => a.GetName().Name == assembly)
                ?.GetType(type, throwOnError: false);

        public static MemberInfo Member(PatchTarget target)
        {
            var type = Type(target);
            if (type == null)
            {
                return null;
            }

            if (target.Kind == TargetKind.Field)
            {
                return AccessTools.DeclaredField(type, target.Member);
            }

            if (target.Parameters == null)
            {
                var named = type.GetMethods(AccessTools.allDeclared).Where(m => m.Name == target.Member).ToList();
                return named.Count == 1 ? named[0] : null;
            }

            var parameters = target.Parameters.Select(AccessTools.TypeByName).ToArray();
            return parameters.Any(p => p == null) ? null : AccessTools.DeclaredMethod(type, target.Member, parameters);
        }

        public static MethodInfo Method(PatchTarget target) => (MethodInfo)Member(target);

        public static FieldInfo Field(PatchTarget target) => (FieldInfo)Member(target);
    }
}
