using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Audit.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261227143743_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "audit");

        migrationBuilder.CreateTable(
            name: "records",
            schema: "audit",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                actor_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                actor_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                action = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                target_type = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                target_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                scope_type = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                scope_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                outcome = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                changes = table.Column<string>(type: "jsonb", nullable: true),
                trace_id = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_records", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "ix_records_actor_type_actor_id_occurred_at",
            schema: "audit",
            table: "records",
            columns: new[] { "actor_type", "actor_id", "occurred_at" });

        migrationBuilder.CreateIndex(
            name: "ix_records_occurred_at_id",
            schema: "audit",
            table: "records",
            columns: new[] { "occurred_at", "id" });

        migrationBuilder.CreateIndex(
            name: "ix_records_target_type_target_id_occurred_at",
            schema: "audit",
            table: "records",
            columns: new[] { "target_type", "target_id", "occurred_at" });

        // Append only. The init script grants the API role full row access to every new table.
        migrationBuilder.Sql("REVOKE UPDATE, DELETE, TRUNCATE ON audit.records FROM business_app");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "records",
            schema: "audit");
    }
}
