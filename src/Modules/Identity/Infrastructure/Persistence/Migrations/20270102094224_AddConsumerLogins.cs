using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Identity.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20270102094224_AddConsumerLogins : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "with_provider",
            schema: "identity",
            table: "consumer_codes",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.CreateTable(
            name: "consumer_logins",
            schema: "identity",
            columns: table => new
            {
                provider = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                subject = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                consumer_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_consumer_logins", x => new { x.provider, x.subject });
                table.ForeignKey(
                    name: "fk_consumer_logins_consumers_consumer_id",
                    column: x => x.consumer_id,
                    principalSchema: "identity",
                    principalTable: "consumers",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_consumer_logins_consumer_id_provider",
            schema: "identity",
            table: "consumer_logins",
            columns: new[] { "consumer_id", "provider" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "consumer_logins",
            schema: "identity");

        migrationBuilder.DropColumn(
            name: "with_provider",
            schema: "identity",
            table: "consumer_codes");
    }
}
