using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Identity.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261228073825_AddSessionAudience : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "audience",
            schema: "identity",
            table: "sessions",
            type: "character varying(8)",
            maxLength: 8,
            nullable: false,
            defaultValue: "admin");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "audience",
            schema: "identity",
            table: "sessions");
    }
}
