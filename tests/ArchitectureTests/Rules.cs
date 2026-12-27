using System.Reflection;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using NetArchTest.Rules;
using Origin.BuildingBlocks.Modules;

namespace Origin.ArchitectureTests;

/// <summary>Each rule returns its violations, so tests can also prove that a rule detects a broken example.</summary>
internal static class Rules
{
    private static readonly string[] OutsideDomain =
    [
        "Microsoft.AspNetCore", "Microsoft.EntityFrameworkCore", "Microsoft.Extensions", "Npgsql", "Amazon",
        "FluentValidation", "Origin.BuildingBlocks.Http", "Origin.BuildingBlocks.Messaging",
        "Origin.BuildingBlocks.Modules", "Origin.BuildingBlocks.Persistence"
    ];

    private static readonly string[] OutOfScopeModules =
        ["Commerce", "Campaign", "Membership", "Cart", "Checkout", "Order", "Payment"];

    /// <summary>Reads the project file, because an unused project reference leaves no trace in the assembly.</summary>
    public static IReadOnlyList<string> ModuleReferences(XDocument project) =>
        [.. project.Descendants("ProjectReference")
            .Select(reference => reference.Attribute("Include")!.Value.Replace('\\', '/'))
            .Select(path => Path.GetFileNameWithoutExtension(path))
            .Intersect(Solution.ModuleNames, StringComparer.OrdinalIgnoreCase)];

    /// <summary>A module exposes only its <see cref="IModule"/>. EF Core generates public migration classes.</summary>
    public static IReadOnlyList<string> PublicInternals(IEnumerable<Type> types) =>
        [.. types.Where(type => type.IsVisible && !typeof(IModule).IsAssignableFrom(type)
                && type.Namespace?.EndsWith(".Migrations", StringComparison.Ordinal) != true)
            .Select(type => type.FullName!)];

    public static IReadOnlyList<string> DomainDependencies(Assembly assembly, string root) =>
        [.. Types.InAssembly(assembly)
            .That().ResideInNamespaceStartingWith($"{root}.Domain")
            .ShouldNot().HaveDependencyOnAny([.. OutsideDomain, $"{root}.Features", $"{root}.Infrastructure"])
            .GetResult().FailingTypeNames ?? []];

    /// <summary>Each module has exactly one DbContext.</summary>
    public static bool HasOneDbContext(IEnumerable<Type> types) =>
        types.Count(type => type.IsSubclassOf(typeof(DbContext))) == 1;

    public static IReadOnlyList<string> OutOfScope(IEnumerable<string> moduleNames) =>
        [.. moduleNames.Where(name => OutOfScopeModules.Any(word => name.Contains(word, StringComparison.OrdinalIgnoreCase)))];
}
