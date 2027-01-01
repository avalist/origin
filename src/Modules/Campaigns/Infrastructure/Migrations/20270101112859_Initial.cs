using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Campaigns.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20270101112859_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "campaigns");

        migrationBuilder.CreateTable(
            name: "campaigns",
            schema: "campaigns",
            columns: table => new
            {
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                id = table.Column<Guid>(type: "uuid", nullable: false),
                type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                version = table.Column<int>(type: "integer", nullable: false),
                text = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                image_id = table.Column<Guid>(type: "uuid", nullable: true),
                image_alt = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                first_day = table.Column<DateOnly>(type: "date", nullable: true),
                days = table.Column<int>(type: "integer", nullable: true),
                first_sent_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                sent_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                ended_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_campaigns", x => new { x.brand_id, x.id });
                table.CheckConstraint("ck_campaigns_status", "status IN ('draft', 'submitted', 'returned', 'taken_back', 'approved', 'refused', 'cancelled')");
                table.CheckConstraint("ck_campaigns_type", "type IN ('product_launch', 'featured_product', 'brand_spotlight')");
            });

        migrationBuilder.CreateTable(
            name: "handler_receipts",
            schema: "campaigns",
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
            schema: "campaigns",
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
            name: "campaign_products",
            schema: "campaigns",
            columns: table => new
            {
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                campaign_id = table.Column<Guid>(type: "uuid", nullable: false),
                product_id = table.Column<Guid>(type: "uuid", nullable: false),
                position = table.Column<int>(type: "integer", nullable: false),
                revision_id = table.Column<Guid>(type: "uuid", nullable: true),
                category = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                taste = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_campaign_products", x => new { x.brand_id, x.campaign_id, x.product_id });
                table.ForeignKey(
                    name: "fk_campaign_products_campaigns_brand_id_campaign_id",
                    columns: x => new { x.brand_id, x.campaign_id },
                    principalSchema: "campaigns",
                    principalTable: "campaigns",
                    principalColumns: new[] { "brand_id", "id" },
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "decisions",
            schema: "campaigns",
            columns: table => new
            {
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                id = table.Column<Guid>(type: "uuid", nullable: false),
                campaign_id = table.Column<Guid>(type: "uuid", nullable: false),
                campaign_version = table.Column<int>(type: "integer", nullable: false),
                decision = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                decided_by = table.Column<Guid>(type: "uuid", nullable: false),
                decided_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_decisions", x => new { x.brand_id, x.id });
                table.ForeignKey(
                    name: "fk_decisions_campaigns_brand_id_campaign_id",
                    columns: x => new { x.brand_id, x.campaign_id },
                    principalSchema: "campaigns",
                    principalTable: "campaigns",
                    principalColumns: new[] { "brand_id", "id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_campaigns_status_first_day",
            schema: "campaigns",
            table: "campaigns",
            columns: new[] { "status", "first_day" });

        migrationBuilder.CreateIndex(
            name: "ix_decisions_brand_id_campaign_id",
            schema: "campaigns",
            table: "decisions",
            columns: new[] { "brand_id", "campaign_id" });

        migrationBuilder.CreateIndex(
            name: "ix_outbox_messages_waiting",
            schema: "campaigns",
            table: "outbox_messages",
            column: "next_attempt_at",
            filter: "processed_at IS NULL AND failed_at IS NULL");

        // A decision never changes.
        migrationBuilder.Sql("REVOKE UPDATE, DELETE, TRUNCATE ON campaigns.decisions FROM business_app;");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "campaign_products",
            schema: "campaigns");

        migrationBuilder.DropTable(
            name: "decisions",
            schema: "campaigns");

        migrationBuilder.DropTable(
            name: "handler_receipts",
            schema: "campaigns");

        migrationBuilder.DropTable(
            name: "outbox_messages",
            schema: "campaigns");

        migrationBuilder.DropTable(
            name: "campaigns",
            schema: "campaigns");
    }
}
