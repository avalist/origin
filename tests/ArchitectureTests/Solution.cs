using System.Reflection;
using System.Xml.Linq;

namespace Origin.ArchitectureTests;

/// <summary>Finds modules on disk, so a new module is covered without editing any test.</summary>
internal static class Solution
{
    public static string Root { get; } = FindRoot();

    public static IReadOnlyList<string> ModuleNames { get; } =
        [.. Directory.GetFiles(Path.Combine(Root, "src", "Modules"), "*.csproj", SearchOption.AllDirectories)
            .Select(path => Path.GetFileNameWithoutExtension(path)).Order(StringComparer.Ordinal)];

    public static XDocument ModuleProject(string name) =>
        XDocument.Load(Path.Combine(Root, "src", "Modules", name, $"{name}.csproj"));

    public static XDocument BuildingBlocksProject { get; } =
        XDocument.Load(Path.Combine(Root, "src", "BuildingBlocks", "BuildingBlocks.csproj"));

    public static IEnumerable<string> ModuleSources(string name) =>
        Directory.GetFiles(Path.Combine(Root, "src", "Modules", name), "*.cs", SearchOption.AllDirectories);

    public static string ModuleNamespace(string name) => $"Origin.Modules.{name}";

    /// <summary>Loading fails if no host composes the module, because its assembly is then not in the output.</summary>
    public static Assembly ModuleAssembly(string name) => Assembly.Load(ModuleNamespace(name));

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Origin.slnx")))
            directory = directory.Parent;

        return directory?.FullName ?? throw new InvalidOperationException("Origin.slnx was not found above the test output.");
    }
}
