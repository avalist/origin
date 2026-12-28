using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.WebApi.IntegrationTests.ReferenceModule.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261228080024_AddBrandNote : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "brand_notes",
            schema: "reference",
            columns: table => new
            {
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                id = table.Column<Guid>(type: "uuid", nullable: false),
                text = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_brand_notes", x => new { x.brand_id, x.id });
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "brand_notes",
            schema: "reference");
    }
}
