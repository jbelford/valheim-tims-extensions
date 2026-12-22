using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using JbMods.TimsExtensions.Patching;
using Mono.Cecil;
using Xunit;

namespace JbMods.TimsExtensions.Tests;

/// <summary>
/// Checks every member the plugin finds by name still exists in the pinned TIMS release and the
/// downloaded Valheim build, so a TIMS or game update that breaks a feature fails CI.
/// </summary>
public class BindingTests
{
    private static readonly Dictionary<string, ModuleDefinition> Modules = new();

    public static TheoryData<string> AllTargets() => new(Targets.All().Select(t => t.ToString()));

    [Theory]
    [MemberData(nameof(AllTargets))]
    public void TargetExists(string description)
    {
        var target = Targets.All().Single(t => t.ToString() == description);
        var type = Module(target.Assembly).GetType(target.Type.Replace('+', '/'));
        Assert.True(type != null, $"Type {target.Type} not found in {target.Assembly}");

        if (target.Kind == TargetKind.Field)
        {
            Assert.Contains(type.Fields, f => f.Name == target.Member);
            return;
        }

        var overloads = type.Methods.Where(m => m.Name == target.Member).ToList();
        Assert.True(overloads.Count > 0, $"Method {target.Member} not found on {target.Type}");
        if (target.Parameters == null)
        {
            Assert.True(overloads.Count == 1, $"{target.Type}.{target.Member} has {overloads.Count} overloads; give its parameters");
            return;
        }

        var expected = target.Parameters.Select(p => p.Replace('+', '/')).ToArray();
        Assert.Contains(overloads, m => m.Parameters.Select(p => p.ParameterType.FullName).SequenceEqual(expected));
    }

    private static ModuleDefinition Module(string assembly)
    {
        if (Modules.TryGetValue(assembly, out var module))
        {
            return module;
        }

        var directory = Metadata(assembly == Targets.Tims ? "TimsDir" : "ValheimManaged");
        var path = Path.Combine(directory, assembly + ".dll");
        Assert.True(File.Exists(path), $"{path} is missing. Run 'mise run deps' first.");
        return Modules[assembly] = ModuleDefinition.ReadModule(path);
    }

    private static string Metadata(string key) =>
        typeof(BindingTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == key).Value
        ?? throw new InvalidOperationException($"No {key} metadata");
}
