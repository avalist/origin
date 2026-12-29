using Origin.BuildingBlocks.Domain;

namespace Origin.ArchitectureTests;

public sealed class ModuleTests
{
    private const string S3Implementation = "Origin.BuildingBlocks.Files.S3";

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
    public void OnlyTheAuditModuleCanUseTheAuditRecord()
    {
        var buildingBlocks = typeof(IDomainEvent).Assembly;

        Assert.DoesNotContain(buildingBlocks.GetExportedTypes(), type => type.Name == "AuditRecord");
        Assert.Empty(Rules.UnexpectedAuditReaders(buildingBlocks));
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void OnlyTheAuditModuleNamesTheAuditTable(string name)
    {
        if (name != "Audit")
        {
            Assert.DoesNotContain(Solution.ModuleSources(name),
                path => !Rules.IsGeneratedModel(path) && Rules.NamesAuditTable(File.ReadAllText(path)));
        }
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void OnlyTheSmtpProviderUsesMailKit(string name) =>
        Assert.Empty(Rules.MailKitUsers(Solution.ModuleAssembly(name), "Origin.Modules.Notification.Infrastructure.Email.Smtp"));

    [Theory]
    [MemberData(nameof(Modules))]
    public void ModuleStoresFilesOnlyThroughTheSharedContract(string name) =>
        Assert.Empty(Rules.AwsSdkUsers(Solution.ModuleAssembly(name), S3Implementation));

    [Fact]
    public void OnlyTheS3ImplementationUsesTheAwsSdk()
    {
        var buildingBlocks = typeof(IDomainEvent).Assembly;

        Assert.Empty(Rules.AwsSdkUsers(buildingBlocks, S3Implementation));
        // Without the exception the rule must find the implementation, or it would pass without checking anything.
        Assert.NotEmpty(Rules.AwsSdkUsers(buildingBlocks, "None"));
    }

    [Fact]
    public void NoOutOfScopeModuleExists() => Assert.Empty(Rules.OutOfScope(Solution.ModuleNames));
}
