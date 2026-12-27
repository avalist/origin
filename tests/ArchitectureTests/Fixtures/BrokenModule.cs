#pragma warning disable // Deliberate violations. RuleTests proves that every rule reports them.
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Domain;

namespace Origin.ArchitectureTests.Fixtures.Broken
{
    public sealed class PublicDbContext : DbContext;

    internal sealed class SecondDbContext : DbContext;

    public sealed class PublicEntity : Entity<int>;

    internal sealed class InternalEntity : Entity<int>;
}

namespace Origin.ArchitectureTests.Fixtures.Broken.Infrastructure
{
    internal sealed class Adapter;
}

namespace Origin.ArchitectureTests.Fixtures.Broken.Domain
{
    internal sealed class UsesAspNetCore
    {
        public int Read(HttpContext context) => context.Response.StatusCode;
    }

    internal sealed class UsesEntityFramework
    {
        public int Save(DbContext context) => context.SaveChanges();
    }

    internal sealed class UsesInfrastructure
    {
        public object Create() => new Infrastructure.Adapter();
    }

    internal sealed class Clean : Entity<int>;
}
