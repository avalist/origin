using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Operations.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261228032038_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "operations");

        migrationBuilder.CreateTable(
            name: "stage_history",
            schema: "operations",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                activity = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                brand_id = table.Column<Guid>(type: "uuid", nullable: true),
                change = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                version = table.Column<int>(type: "integer", nullable: false),
                operator_id = table.Column<Guid>(type: "uuid", nullable: false),
                occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                alternate_channel = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                environment = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                recovery_period = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                gates = table.Column<string[]>(type: "text[]", nullable: true),
                policy_version = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                ends_on = table.Column<DateOnly>(type: "date", nullable: true),
                founder_name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                authorized_on = table.Column<DateOnly>(type: "date", nullable: true),
                evidence_reference = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_stage_history", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "stage_states",
            schema: "operations",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                activity = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                brand_id = table.Column<Guid>(type: "uuid", nullable: true),
                version = table.Column<int>(type: "integer", nullable: false),
                approval_approved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                approval_authorized_on = table.Column<DateOnly>(type: "date", nullable: true),
                approval_ends_on = table.Column<DateOnly>(type: "date", nullable: true),
                approval_environment = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                approval_evidence_reference = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                approval_founder_name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                approval_gates = table.Column<string[]>(type: "text[]", nullable: true),
                approval_policy_version = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                approval_recovery_period = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                approval_revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                pause_alternate_channel = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                pause_paused_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                pause_reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_stage_states", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "ix_stage_history_activity_occurred_at_id",
            schema: "operations",
            table: "stage_history",
            columns: new[] { "activity", "occurred_at", "id" });

        migrationBuilder.CreateIndex(
            name: "ix_stage_states_activity_brand_id",
            schema: "operations",
            table: "stage_states",
            columns: new[] { "activity", "brand_id" },
            unique: true)
            .Annotation("Npgsql:NullsDistinct", false);

        // Append only. The init script grants the API role full row access to every new table.
        migrationBuilder.Sql("REVOKE UPDATE, DELETE, TRUNCATE ON operations.stage_history FROM business_app");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "stage_history",
            schema: "operations");

        migrationBuilder.DropTable(
            name: "stage_states",
            schema: "operations");
    }
}
