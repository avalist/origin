using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using NetArchTest.Rules;
using Origin.BuildingBlocks.Modules;

namespace Origin.ArchitectureTests;

/// <summary>Each rule returns its violations, so tests can also prove that a rule detects a broken example.</summary>
internal static partial class Rules
{
    private static readonly string[] OutsideDomain =
    [
        "Microsoft.AspNetCore", "Microsoft.EntityFrameworkCore", "Microsoft.Extensions", "Npgsql", "Amazon",
        "FluentValidation", "Origin.BuildingBlocks.Auditing", "Origin.BuildingBlocks.Files", "Origin.BuildingBlocks.Http", "Origin.BuildingBlocks.Messaging",
        "Origin.BuildingBlocks.Modules", "Origin.BuildingBlocks.Persistence", "Origin.BuildingBlocks.Security"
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

    /// <summary>Types that use MailKit or its message library outside the SMTP provider.</summary>
    public static IReadOnlyList<string> MailKitUsers(Assembly assembly, string provider) =>
        [.. Types.InAssembly(assembly)
            .That().DoNotResideInNamespaceStartingWith(provider)
            .ShouldNot().HaveDependencyOnAny("MailKit", "MimeKit")
            .GetResult().FailingTypeNames ?? []];

    /// <summary>Types that use the AWS SDK outside the S3 implementation of the private file store.</summary>
    public static IReadOnlyList<string> AwsSdkUsers(Assembly assembly, string implementation) =>
        [.. Types.InAssembly(assembly)
            .That().DoNotResideInNamespaceStartingWith(implementation)
            .ShouldNot().HaveDependencyOnAny("Amazon")
            .GetResult().FailingTypeNames ?? []];

    /// <summary>Each module has exactly one DbContext.</summary>
    public static bool HasOneDbContext(IEnumerable<Type> types) =>
        types.Count(type => type.IsSubclassOf(typeof(DbContext))) == 1;

    /// <summary>Assemblies, other than the Audit module, that can see internal types such as the audit record.</summary>
    public static IReadOnlyList<string> UnexpectedAuditReaders(Assembly buildingBlocks) =>
        [.. buildingBlocks.GetCustomAttributes<InternalsVisibleToAttribute>()
            .Select(attribute => attribute.AssemblyName)
            .Where(name => name != "Origin.Modules.Audit")];

    /// <summary>
    /// A module that appends audit records has the excluded table in the model files that EF Core generates.
    /// Migrations themselves stay checked, so one cannot touch the table by hand.
    /// </summary>
    public static bool IsGeneratedModel(string path) =>
        path.EndsWith(".Designer.cs", StringComparison.Ordinal) || path.EndsWith("ModelSnapshot.cs", StringComparison.Ordinal);

    /// <summary>The compiler cannot see SQL or a second mapping, so this looks for them in the source text.</summary>
    public static bool NamesAuditTable(string source) => AuditTable().IsMatch(source);

    [GeneratedRegex(@"audit""?\.""?records|""records""\s*,\s*""audit""|AuditingExtensions\.(Schema|Table)", RegexOptions.IgnoreCase)]
    private static partial Regex AuditTable();

    public static IReadOnlyList<string> OutOfScope(IEnumerable<string> moduleNames) =>
        [.. moduleNames.Where(name => OutOfScopeModules.Any(word => name.Contains(word, StringComparison.OrdinalIgnoreCase)))];
}
