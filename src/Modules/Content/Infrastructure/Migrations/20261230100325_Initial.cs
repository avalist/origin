using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Content.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261230100325_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "content");

        migrationBuilder.CreateTable(
            name: "handler_receipts",
            schema: "content",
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
            schema: "content",
            columns: table => new
            {
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                id = table.Column<Guid>(type: "uuid", nullable: false),
                object_key = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                content_type = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                rights_confirmed_by = table.Column<Guid>(type: "uuid", nullable: false),
                rights_confirmed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                state = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_images", x => new { x.brand_id, x.id });
            });

        migrationBuilder.CreateTable(
            name: "outbox_messages",
            schema: "content",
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
            name: "storefront_versions",
            schema: "content",
            columns: table => new
            {
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                id = table.Column<Guid>(type: "uuid", nullable: false),
                number = table.Column<int>(type: "integer", nullable: false),
                cms_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                save_id = table.Column<Guid>(type: "uuid", nullable: false),
                content_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                schema_version = table.Column<int>(type: "integer", nullable: false),
                saved_by = table.Column<Guid>(type: "uuid", nullable: false),
                saved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_storefront_versions", x => new { x.brand_id, x.id });
            });

        migrationBuilder.CreateTable(
            name: "publications",
            schema: "content",
            columns: table => new
            {
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                id = table.Column<Guid>(type: "uuid", nullable: false),
                version_id = table.Column<Guid>(type: "uuid", nullable: false),
                generation = table.Column<int>(type: "integer", nullable: false),
                status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                requested_by = table.Column<Guid>(type: "uuid", nullable: false),
                requested_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                finished_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                failure_code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_publications", x => new { x.brand_id, x.id });
                table.CheckConstraint("ck_publications_status", "status IN ('pending', 'acknowledged', 'superseded', 'failed')");
                table.ForeignKey(
                    name: "fk_publications_storefront_versions_brand_id_version_id",
                    columns: x => new { x.brand_id, x.version_id },
                    principalSchema: "content",
                    principalTable: "storefront_versions",
                    principalColumns: new[] { "brand_id", "id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "version_images",
            schema: "content",
            columns: table => new
            {
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                version_id = table.Column<Guid>(type: "uuid", nullable: false),
                image_id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_version_images", x => new { x.brand_id, x.version_id, x.image_id });
                table.ForeignKey(
                    name: "fk_version_images_images_brand_id_image_id",
                    columns: x => new { x.brand_id, x.image_id },
                    principalSchema: "content",
                    principalTable: "images",
                    principalColumns: new[] { "brand_id", "id" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_version_images_storefront_versions_brand_id_version_id",
                    columns: x => new { x.brand_id, x.version_id },
                    principalSchema: "content",
                    principalTable: "storefront_versions",
                    principalColumns: new[] { "brand_id", "id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "storefronts",
            schema: "content",
            columns: table => new
            {
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                document_id = table.Column<Guid>(type: "uuid", nullable: true),
                version = table.Column<int>(type: "integer", nullable: false),
                current_version_id = table.Column<Guid>(type: "uuid", nullable: true),
                acknowledged_publication_id = table.Column<Guid>(type: "uuid", nullable: true),
                publication_generation = table.Column<int>(type: "integer", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_storefronts", x => x.brand_id);
                table.ForeignKey(
                    name: "fk_storefronts_publications_brand_id_acknowledged_publication_",
                    columns: x => new { x.brand_id, x.acknowledged_publication_id },
                    principalSchema: "content",
                    principalTable: "publications",
                    principalColumns: new[] { "brand_id", "id" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_storefronts_storefront_versions_brand_id_current_version_id",
                    columns: x => new { x.brand_id, x.current_version_id },
                    principalSchema: "content",
                    principalTable: "storefront_versions",
                    principalColumns: new[] { "brand_id", "id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_outbox_messages_waiting",
            schema: "content",
            table: "outbox_messages",
            column: "next_attempt_at",
            filter: "processed_at IS NULL AND failed_at IS NULL");

        migrationBuilder.CreateIndex(
            name: "ix_publications_brand_id",
            schema: "content",
            table: "publications",
            column: "brand_id",
            unique: true,
            filter: "status = 'pending'");

        migrationBuilder.CreateIndex(
            name: "ix_publications_brand_id_generation",
            schema: "content",
            table: "publications",
            columns: new[] { "brand_id", "generation" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_publications_brand_id_version_id",
            schema: "content",
            table: "publications",
            columns: new[] { "brand_id", "version_id" });

        migrationBuilder.CreateIndex(
            name: "ix_storefront_versions_brand_id_number",
            schema: "content",
            table: "storefront_versions",
            columns: new[] { "brand_id", "number" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_storefront_versions_brand_id_save_id",
            schema: "content",
            table: "storefront_versions",
            columns: new[] { "brand_id", "save_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_storefronts_brand_id_acknowledged_publication_id",
            schema: "content",
            table: "storefronts",
            columns: new[] { "brand_id", "acknowledged_publication_id" });

        migrationBuilder.CreateIndex(
            name: "ix_storefronts_brand_id_current_version_id",
            schema: "content",
            table: "storefronts",
            columns: new[] { "brand_id", "current_version_id" });

        migrationBuilder.CreateIndex(
            name: "ix_version_images_brand_id_image_id",
            schema: "content",
            table: "version_images",
            columns: new[] { "brand_id", "image_id" });

        // A saved version never changes. A publication only records what happens to it.
        migrationBuilder.Sql("""
            REVOKE UPDATE, DELETE, TRUNCATE ON content.storefront_versions, content.version_images FROM business_app;
            REVOKE DELETE, TRUNCATE ON content.publications FROM business_app;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "handler_receipts",
            schema: "content");

        migrationBuilder.DropTable(
            name: "outbox_messages",
            schema: "content");

        migrationBuilder.DropTable(
            name: "storefronts",
            schema: "content");

        migrationBuilder.DropTable(
            name: "version_images",
            schema: "content");

        migrationBuilder.DropTable(
            name: "publications",
            schema: "content");

        migrationBuilder.DropTable(
            name: "images",
            schema: "content");

        migrationBuilder.DropTable(
            name: "storefront_versions",
            schema: "content");
    }
}
