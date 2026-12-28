using System.Reflection;

namespace Origin.ArchitectureTests;

public sealed class ModuleListTests
{
    [Theory]
    [InlineData("Origin.WebApi")]
    [InlineData("Origin.MigrationService")]
    [InlineData("Origin.BackgroundJobs")]
    public void HostComposesEveryModule(string host) =>
        Assert.Equal(Solution.ModuleNames, ModulesUsedBy(Assembly.Load(host)));

    // The compiler records a reference only when the host uses the module class, so this reads the real list.
    private static IEnumerable<string> ModulesUsedBy(Assembly host) =>
        host.GetReferencedAssemblies()
            .Select(reference => reference.Name!)
            .Where(name => name.StartsWith("Origin.Modules.", StringComparison.Ordinal))
            .Select(name => name["Origin.Modules.".Length..])
            .Order(StringComparer.Ordinal);
}
