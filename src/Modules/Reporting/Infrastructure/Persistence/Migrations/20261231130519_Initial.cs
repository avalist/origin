using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Reporting.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261231130519_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "reporting");

        migrationBuilder.CreateTable(
            name: "daily_counts",
            schema: "reporting",
            columns: table => new
            {
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                day = table.Column<DateOnly>(type: "date", nullable: false),
                product_id = table.Column<Guid>(type: "uuid", nullable: false),
                type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                signed_in = table.Column<bool>(type: "boolean", nullable: false),
                count = table.Column<long>(type: "bigint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_daily_counts", x => new { x.brand_id, x.day, x.product_id, x.type, x.signed_in });
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "daily_counts",
            schema: "reporting");
    }
}
