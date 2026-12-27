using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.WebApi.IntegrationTests.ReferenceModule.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261227121831_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "reference");

        migrationBuilder.CreateTable(
            name: "items",
            schema: "reference",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                quantity = table.Column<int>(type: "integer", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_items", x => x.id);
                table.CheckConstraint("ck_items_quantity", "quantity >= 0");
            });

        migrationBuilder.CreateIndex(
            name: "ix_items_name",
            schema: "reference",
            table: "items",
            column: "name",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "items",
            schema: "reference");
    }
}
