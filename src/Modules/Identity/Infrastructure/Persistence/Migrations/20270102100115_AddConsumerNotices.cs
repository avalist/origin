using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Identity.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20270102100115_AddConsumerNotices : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "consumer_id",
            schema: "identity",
            table: "consumer_codes",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "purpose",
            schema: "identity",
            table: "consumer_codes",
            type: "character varying(16)",
            maxLength: 16,
            nullable: false,
            defaultValue: "sign_in");

        migrationBuilder.CreateTable(
            name: "consumer_notices",
            schema: "identity",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                address = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_consumer_notices", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "ix_consumer_codes_consumer_id",
            schema: "identity",
            table: "consumer_codes",
            column: "consumer_id");

        migrationBuilder.AddForeignKey(
            name: "fk_consumer_codes_consumers_consumer_id",
            schema: "identity",
            table: "consumer_codes",
            column: "consumer_id",
            principalSchema: "identity",
            principalTable: "consumers",
            principalColumn: "id",
            onDelete: ReferentialAction.Cascade);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "fk_consumer_codes_consumers_consumer_id",
            schema: "identity",
            table: "consumer_codes");

        migrationBuilder.DropTable(
            name: "consumer_notices",
            schema: "identity");

        migrationBuilder.DropIndex(
            name: "ix_consumer_codes_consumer_id",
            schema: "identity",
            table: "consumer_codes");

        migrationBuilder.DropColumn(
            name: "consumer_id",
            schema: "identity",
            table: "consumer_codes");

        migrationBuilder.DropColumn(
            name: "purpose",
            schema: "identity",
            table: "consumer_codes");
    }
}
