using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.WebApi.IntegrationTests.ReferenceModule.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261227121835_AddItemNote : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "note",
            schema: "reference",
            table: "items",
            type: "text",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "note",
            schema: "reference",
            table: "items");
    }
}
