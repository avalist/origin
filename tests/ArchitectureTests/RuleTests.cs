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
    public void ReportsAMissingOrSecondDbContext()
    {
        Assert.False(Rules.HasOneDbContext([typeof(PublicEntity)]));
        Assert.False(Rules.HasOneDbContext([typeof(PublicDbContext), typeof(SecondDbContext)]));
    }

    [Fact]
    public void ReportsOutOfScopeModules() =>
        Assert.Equal(["CampaignTools", "Membership"], Rules.OutOfScope(["CampaignTools", "Identity", "Membership"]));
}
