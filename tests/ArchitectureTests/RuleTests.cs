using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using Origin.ArchitectureTests.Fixtures.Broken;

namespace Origin.ArchitectureTests;

/// <summary>Proves that each rule fails when the code breaks it.</summary>
public sealed class RuleTests
{
    [Theory]
    [InlineData("../Identity/Identity.csproj")]
    [InlineData(@"..\Identity\Identity.csproj")]
    public void ReportsAReferenceToAModule(string path)
    {
        var project = new XDocument(new XElement("Project", new XElement("ItemGroup",
            new XElement("ProjectReference", new XAttribute("Include", path)),
            new XElement("ProjectReference", new XAttribute("Include", "../../BuildingBlocks/BuildingBlocks.csproj")))));

        Assert.Equal("Identity", Assert.Single(Rules.ModuleReferences(project)));
    }

    [Fact]
    public void ReportsPublicDbContextsAndEntities() =>
        Assert.Equal(
            [typeof(PublicDbContext).FullName!, typeof(PublicEntity).FullName!],
            Rules.PublicInternals([typeof(PublicDbContext), typeof(PublicEntity), typeof(InternalEntity)]));

    [Fact]
    public void ReportsDomainTypesWithOutsideDependencies()
    {
        var root = typeof(PublicEntity).Namespace!;

        Assert.Equal(
            [$"{root}.Domain.UsesAspNetCore", $"{root}.Domain.UsesEntityFramework", $"{root}.Domain.UsesInfrastructure"],
            Rules.DomainDependencies(typeof(RuleTests).Assembly, root).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void ReportsMailKitOutsideTheSmtpProvider() =>
        Assert.Contains("Origin.Modules.Notification.Infrastructure.Email.Smtp.SmtpEmailSender",
            Rules.MailKitUsers(Solution.ModuleAssembly("Notification"), "Origin.Modules.Notification.Domain"));

    [Fact]
    public void ReportsAMissingOrSecondDbContext()
    {
        Assert.False(Rules.HasOneDbContext([typeof(PublicEntity)]));
        Assert.False(Rules.HasOneDbContext([typeof(PublicDbContext), typeof(SecondDbContext)]));
    }

    [Fact]
    public void ReportsAnotherAssemblyThatCanSeeAuditRecords()
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("Friendly"), AssemblyBuilderAccess.Run);
        var friend = typeof(InternalsVisibleToAttribute).GetConstructor([typeof(string)])!;
        assembly.SetCustomAttribute(new CustomAttributeBuilder(friend, ["Origin.Modules.Audit"]));
        assembly.SetCustomAttribute(new CustomAttributeBuilder(friend, ["Origin.Modules.Identity"]));

        Assert.Equal(["Origin.Modules.Identity"], Rules.UnexpectedAuditReaders(assembly));
    }

    [Theory]
    [InlineData("SELECT * FROM audit.records", true)]
    [InlineData("SELECT * FROM \"audit\".\"records\"", true)]
    [InlineData("entity.ToTable(\"records\", \"audit\")", true)]
    [InlineData("modelBuilder.MapAuditAppend(); // audit.read", false)]
    public void ReportsSourceThatNamesTheAuditTable(string source, bool expected) =>
        Assert.Equal(expected, Rules.NamesAuditTable(source));

    [Theory]
    [InlineData("Migrations/20260101000000_Add.Designer.cs", true)]
    [InlineData("Migrations/IdentityDbContextModelSnapshot.cs", true)]
    [InlineData("Migrations/20260101000000_Add.cs", false)]
    public void SkipsOnlyGeneratedModelFiles(string path, bool expected) =>
        Assert.Equal(expected, Rules.IsGeneratedModel(path));

    [Fact]
    public void ReportsOutOfScopeModules() =>
        Assert.Equal(["CampaignTools", "Membership"], Rules.OutOfScope(["CampaignTools", "Identity", "Membership"]));
}
