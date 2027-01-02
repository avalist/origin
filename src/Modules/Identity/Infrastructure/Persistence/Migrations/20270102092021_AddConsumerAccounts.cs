using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Identity.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20270102092021_AddConsumerAccounts : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "consumer_codes",
            schema: "identity",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                protected_code = table.Column<string>(type: "text", nullable: false),
                browser_hash = table.Column<byte[]>(type: "bytea", nullable: false),
                tries = table.Column<int>(type: "integer", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                used_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_consumer_codes", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "consumers",
            schema: "identity",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_consumers", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "handler_receipts",
            schema: "identity",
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
            name: "outbox_messages",
            schema: "identity",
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
            name: "consumer_sessions",
            schema: "identity",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                consumer_id = table.Column<Guid>(type: "uuid", nullable: false),
                token_hash = table.Column<byte[]>(type: "bytea", nullable: false),
                signed_in_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                last_used_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_consumer_sessions", x => x.id);
                table.ForeignKey(
                    name: "fk_consumer_sessions_consumers_consumer_id",
                    column: x => x.consumer_id,
                    principalSchema: "identity",
                    principalTable: "consumers",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_consumer_codes_browser_hash",
            schema: "identity",
            table: "consumer_codes",
            column: "browser_hash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_consumer_codes_email_created_at",
            schema: "identity",
            table: "consumer_codes",
            columns: new[] { "email", "created_at" });

        migrationBuilder.CreateIndex(
            name: "ix_consumer_sessions_consumer_id",
            schema: "identity",
            table: "consumer_sessions",
            column: "consumer_id");

        migrationBuilder.CreateIndex(
            name: "ix_consumer_sessions_token_hash",
            schema: "identity",
            table: "consumer_sessions",
            column: "token_hash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_consumers_email",
            schema: "identity",
            table: "consumers",
            column: "email",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_outbox_messages_waiting",
            schema: "identity",
            table: "outbox_messages",
            column: "next_attempt_at",
            filter: "processed_at IS NULL AND failed_at IS NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "consumer_codes",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "consumer_sessions",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "handler_receipts",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "outbox_messages",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "consumers",
            schema: "identity");
    }
}
