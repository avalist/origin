using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Catalogue.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261229142811_ProductImages : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "cover_image_id",
            schema: "catalogue",
            table: "drafts",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "handler_receipts",
            schema: "catalogue",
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
            name: "images",
            schema: "catalogue",
            columns: table => new
            {
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                product_id = table.Column<Guid>(type: "uuid", nullable: false),
                id = table.Column<Guid>(type: "uuid", nullable: false),
                object_key = table.Column<string>(type: "text", nullable: false),
                content_type = table.Column<string>(type: "text", nullable: false),
                rights_confirmed_by = table.Column<Guid>(type: "uuid", nullable: false),
                rights_confirmed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                state = table.Column<string>(type: "text", nullable: false),
                position = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_images", x => new { x.brand_id, x.product_id, x.id });
                table.ForeignKey(
                    name: "fk_images_drafts_brand_id_product_id",
                    columns: x => new { x.brand_id, x.product_id },
                    principalSchema: "catalogue",
                    principalTable: "drafts",
                    principalColumns: new[] { "brand_id", "product_id" },
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "outbox_messages",
            schema: "catalogue",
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
            name: "ix_images_id",
            schema: "catalogue",
            table: "images",
            column: "id",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_outbox_messages_waiting",
            schema: "catalogue",
            table: "outbox_messages",
            column: "next_attempt_at",
            filter: "processed_at IS NULL AND failed_at IS NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "handler_receipts",
            schema: "catalogue");

        migrationBuilder.DropTable(
            name: "images",
            schema: "catalogue");

        migrationBuilder.DropTable(
            name: "outbox_messages",
            schema: "catalogue");

        migrationBuilder.DropColumn(
            name: "cover_image_id",
            schema: "catalogue",
            table: "drafts");
    }
}
