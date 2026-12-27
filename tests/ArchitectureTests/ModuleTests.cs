using Origin.BuildingBlocks.Domain;

namespace Origin.ArchitectureTests;

public sealed class ModuleTests
{
    public static TheoryData<string> Modules => [.. Solution.ModuleNames];

    [Theory]
    [MemberData(nameof(Modules))]
    public void ModuleDoesNotReferenceAnotherModule(string name) =>
        Assert.Empty(Rules.ModuleReferences(Solution.ModuleProject(name)));

    [Fact]
    public void BuildingBlocksDoesNotReferenceAModule() =>
        Assert.Empty(Rules.ModuleReferences(Solution.BuildingBlocksProject));

    [Theory]
    [MemberData(nameof(Modules))]
    public void ModuleExposesOnlyItsModuleClass(string name) =>
        Assert.Empty(Rules.PublicInternals(Solution.ModuleAssembly(name).GetTypes()));

    [Theory]
    [MemberData(nameof(Modules))]
    public void ModuleDomainHasNoOutsideDependencies(string name) =>
        Assert.Empty(Rules.DomainDependencies(Solution.ModuleAssembly(name), Solution.ModuleNamespace(name)));

    [Theory]
    [MemberData(nameof(Modules))]
    public void ModuleHasOneDbContext(string name) =>
        Assert.True(Rules.HasOneDbContext(Solution.ModuleAssembly(name).GetTypes()));

    [Fact]
    public void SharedDomainHasNoOutsideDependencies() =>
        Assert.Empty(Rules.DomainDependencies(typeof(IDomainEvent).Assembly, "Origin.BuildingBlocks"));

    [Fact]
    public void NoOutOfScopeModuleExists() => Assert.Empty(Rules.OutOfScope(Solution.ModuleNames));
}
