using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Engagement.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20270102151131_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "engagement");

        migrationBuilder.CreateTable(
            name: "favorites",
            schema: "engagement",
            columns: table => new
            {
                consumer_id = table.Column<Guid>(type: "uuid", nullable: false),
                product_id = table.Column<Guid>(type: "uuid", nullable: false),
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_favorites", x => new { x.consumer_id, x.product_id });
            });

        migrationBuilder.CreateTable(
            name: "follows",
            schema: "engagement",
            columns: table => new
            {
                consumer_id = table.Column<Guid>(type: "uuid", nullable: false),
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_follows", x => new { x.consumer_id, x.brand_id });
            });

        migrationBuilder.CreateTable(
            name: "handler_receipts",
            schema: "engagement",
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
            schema: "engagement",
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

        migrationBuilder.CreateIndex(
            name: "ix_favorites_consumer_id_created_at_product_id",
            schema: "engagement",
            table: "favorites",
            columns: new[] { "consumer_id", "created_at", "product_id" });

        migrationBuilder.CreateIndex(
            name: "ix_outbox_messages_waiting",
            schema: "engagement",
            table: "outbox_messages",
            column: "next_attempt_at",
            filter: "processed_at IS NULL AND failed_at IS NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "favorites",
            schema: "engagement");

        migrationBuilder.DropTable(
            name: "follows",
            schema: "engagement");

        migrationBuilder.DropTable(
            name: "handler_receipts",
            schema: "engagement");

        migrationBuilder.DropTable(
            name: "outbox_messages",
            schema: "engagement");
    }
}
