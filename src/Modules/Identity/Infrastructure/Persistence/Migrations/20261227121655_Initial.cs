using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Identity.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261227121655_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema("identity");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // The schema stays, because it also holds the migration history table.
    }
}
