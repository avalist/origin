using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Notification.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261228042241_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "notification");

        migrationBuilder.CreateTable(
            name: "handler_receipts",
            schema: "notification",
            columns: table => new
            {
                event_id = table.Column<Guid>(type: "uuid", nullable: false),
                handler = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                handled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_handler_receipts", x => new { x.event_id, x.handler });
            });

        migrationBuilder.CreateTable(
            name: "notices",
            schema: "notification",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                event_id = table.Column<Guid>(type: "uuid", nullable: false),
                account_id = table.Column<Guid>(type: "uuid", nullable: false),
                template_key = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                template_version = table.Column<int>(type: "integer", nullable: false),
                activity = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                is_for_one_brand = table.Column<bool>(type: "boolean", nullable: false),
                occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                read_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_notices", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "outbox_messages",
            schema: "notification",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                type = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                payload = table.Column<string>(type: "jsonb", nullable: false),
                aggregate_id = table.Column<Guid>(type: "uuid", nullable: false),
                aggregate_version = table.Column<int>(type: "integer", nullable: false),
                occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                recovery_period = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                trace_parent = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                attempts = table.Column<int>(type: "integer", nullable: false),
                next_attempt_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                lease_id = table.Column<Guid>(type: "uuid", nullable: true),
                lease_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                processed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                failed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                error_code = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_outbox_messages", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "emails",
            schema: "notification",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                notice_id = table.Column<Guid>(type: "uuid", nullable: false),
                skipped_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_emails", x => x.id);
                table.ForeignKey(
                    name: "fk_emails_notices_notice_id",
                    column: x => x.notice_id,
                    principalSchema: "notification",
                    principalTable: "notices",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "email_attempts",
            schema: "notification",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                email_id = table.Column<Guid>(type: "uuid", nullable: false),
                started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ended_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                result = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_email_attempts", x => x.id);
                table.ForeignKey(
                    name: "fk_email_attempts_emails_email_id",
                    column: x => x.email_id,
                    principalSchema: "notification",
                    principalTable: "emails",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_email_attempts_email_id",
            schema: "notification",
            table: "email_attempts",
            column: "email_id");

        migrationBuilder.CreateIndex(
            name: "ix_emails_notice_id",
            schema: "notification",
            table: "emails",
            column: "notice_id",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_notices_account_id_occurred_at_id",
            schema: "notification",
            table: "notices",
            columns: new[] { "account_id", "occurred_at", "id" });

        migrationBuilder.CreateIndex(
            name: "ix_notices_event_id_account_id",
            schema: "notification",
            table: "notices",
            columns: new[] { "event_id", "account_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_outbox_messages_waiting",
            schema: "notification",
            table: "outbox_messages",
            column: "next_attempt_at",
            filter: "processed_at IS NULL AND failed_at IS NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "email_attempts",
            schema: "notification");

        migrationBuilder.DropTable(
            name: "handler_receipts",
            schema: "notification");

        migrationBuilder.DropTable(
            name: "outbox_messages",
            schema: "notification");

        migrationBuilder.DropTable(
            name: "emails",
            schema: "notification");

        migrationBuilder.DropTable(
            name: "notices",
            schema: "notification");
    }
}
