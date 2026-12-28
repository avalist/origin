using Microsoft.EntityFrameworkCore.Design;
using Origin.BuildingBlocks.Persistence;

namespace Origin.Modules.Notification.Infrastructure.Persistence;

/// <summary>Used only by <c>dotnet ef</c>. Adding a migration does not connect to the database.</summary>
internal sealed class NotificationDbContextFactory : IDesignTimeDbContextFactory<NotificationDbContext>
{
    public NotificationDbContext CreateDbContext(string[] args) =>
        new(ModuleDatabase.CreateOptions<NotificationDbContext>("Host=localhost;Database=businessdb", NotificationDbContext.Schema));
}
