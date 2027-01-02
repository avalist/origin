using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Campaigns.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20270102063935_Seasons : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "seasons",
            schema: "campaigns",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                text = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                first_day = table.Column<DateOnly>(type: "date", nullable: false),
                last_day = table.Column<DateOnly>(type: "date", nullable: false),
                last_request_day = table.Column<DateOnly>(type: "date", nullable: false),
                product_limit = table.Column<int>(type: "integer", nullable: false),
                status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                version = table.Column<int>(type: "integer", nullable: false),
                first_approved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_seasons", x => x.id);
                table.CheckConstraint("ck_seasons_status", "status IN ('draft', 'open', 'closed')");
            });

        // No two seasons share a day, whatever their state.
        migrationBuilder.Sql("""
            ALTER TABLE campaigns.seasons ADD CONSTRAINT ex_seasons_days
                EXCLUDE USING gist (daterange(first_day, last_day, '[]') WITH &&);
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "seasons",
            schema: "campaigns");
    }
}
