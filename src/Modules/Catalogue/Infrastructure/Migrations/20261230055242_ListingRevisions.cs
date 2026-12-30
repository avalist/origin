using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Catalogue.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261230055242_ListingRevisions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "listing_revisions",
            schema: "catalogue",
            columns: table => new
            {
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                product_id = table.Column<Guid>(type: "uuid", nullable: false),
                id = table.Column<Guid>(type: "uuid", nullable: false),
                number = table.Column<int>(type: "integer", nullable: false),
                draft_version = table.Column<int>(type: "integer", nullable: false),
                brand_name = table.Column<string>(type: "text", nullable: false),
                category = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                description = table.Column<string>(type: "character varying(5000)", maxLength: 5000, nullable: false),
                claims = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                attributes = table.Column<string>(type: "jsonb", nullable: false),
                primary_taste = table.Column<Guid>(type: "uuid", nullable: false),
                cover_image_id = table.Column<Guid>(type: "uuid", nullable: false),
                submitted_by = table.Column<Guid>(type: "uuid", nullable: false),
                submitted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                recalled_by = table.Column<Guid>(type: "uuid", nullable: true),
                recalled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                decided_by = table.Column<Guid>(type: "uuid", nullable: true),
                decided_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                decision_reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                version = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_listing_revisions", x => new { x.brand_id, x.product_id, x.id });
                table.CheckConstraint("ck_listing_revisions_status", "status IN ('submitted', 'recalled', 'correction_required', 'rejected', 'approved')");
                table.ForeignKey(
                    name: "fk_listing_revisions_products_brand_id_product_id",
                    columns: x => new { x.brand_id, x.product_id },
                    principalSchema: "catalogue",
                    principalTable: "products",
                    principalColumns: new[] { "brand_id", "id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "listing_approvals",
            schema: "catalogue",
            columns: table => new
            {
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                product_id = table.Column<Guid>(type: "uuid", nullable: false),
                revision_id = table.Column<Guid>(type: "uuid", nullable: false),
                approved_by = table.Column<Guid>(type: "uuid", nullable: false),
                started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                valid_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ended_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                ended_by = table.Column<Guid>(type: "uuid", nullable: true),
                end_reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_listing_approvals", x => new { x.brand_id, x.product_id, x.revision_id });
                table.ForeignKey(
                    name: "fk_listing_approvals_listing_revisions_brand_id_product_id_rev",
                    columns: x => new { x.brand_id, x.product_id, x.revision_id },
                    principalSchema: "catalogue",
                    principalTable: "listing_revisions",
                    principalColumns: new[] { "brand_id", "product_id", "id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "revision_images",
            schema: "catalogue",
            columns: table => new
            {
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                product_id = table.Column<Guid>(type: "uuid", nullable: false),
                revision_id = table.Column<Guid>(type: "uuid", nullable: false),
                image_id = table.Column<Guid>(type: "uuid", nullable: false),
                position = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_revision_images", x => new { x.brand_id, x.product_id, x.revision_id, x.image_id });
                table.ForeignKey(
                    name: "fk_revision_images_images_brand_id_product_id_image_id",
                    columns: x => new { x.brand_id, x.product_id, x.image_id },
                    principalSchema: "catalogue",
                    principalTable: "images",
                    principalColumns: new[] { "brand_id", "product_id", "id" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_revision_images_listing_revisions_brand_id_product_id_revis",
                    columns: x => new { x.brand_id, x.product_id, x.revision_id },
                    principalSchema: "catalogue",
                    principalTable: "listing_revisions",
                    principalColumns: new[] { "brand_id", "product_id", "id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "revision_terms",
            schema: "catalogue",
            columns: table => new
            {
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                product_id = table.Column<Guid>(type: "uuid", nullable: false),
                revision_id = table.Column<Guid>(type: "uuid", nullable: false),
                term_id = table.Column<Guid>(type: "uuid", nullable: false),
                term_version = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_revision_terms", x => new { x.brand_id, x.product_id, x.revision_id, x.term_id });
                table.ForeignKey(
                    name: "fk_revision_terms_listing_revisions_brand_id_product_id_revisi",
                    columns: x => new { x.brand_id, x.product_id, x.revision_id },
                    principalSchema: "catalogue",
                    principalTable: "listing_revisions",
                    principalColumns: new[] { "brand_id", "product_id", "id" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_revision_terms_term_history_term_id_term_version",
                    columns: x => new { x.term_id, x.term_version },
                    principalSchema: "catalogue",
                    principalTable: "term_history",
                    principalColumns: new[] { "term_id", "version" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "revision_variants",
            schema: "catalogue",
            columns: table => new
            {
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                product_id = table.Column<Guid>(type: "uuid", nullable: false),
                revision_id = table.Column<Guid>(type: "uuid", nullable: false),
                id = table.Column<Guid>(type: "uuid", nullable: false),
                grams = table.Column<int>(type: "integer", nullable: false),
                format = table.Column<Guid>(type: "uuid", nullable: false),
                grind = table.Column<Guid>(type: "uuid", nullable: true),
                satang = table.Column<long>(type: "bigint", nullable: false),
                availability = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_revision_variants", x => new { x.brand_id, x.product_id, x.revision_id, x.id });
                table.ForeignKey(
                    name: "fk_revision_variants_listing_revisions_brand_id_product_id_rev",
                    columns: x => new { x.brand_id, x.product_id, x.revision_id },
                    principalSchema: "catalogue",
                    principalTable: "listing_revisions",
                    principalColumns: new[] { "brand_id", "product_id", "id" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_revision_variants_terms_format",
                    column: x => x.format,
                    principalSchema: "catalogue",
                    principalTable: "terms",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_revision_variants_terms_grind",
                    column: x => x.grind,
                    principalSchema: "catalogue",
                    principalTable: "terms",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_listing_revisions_brand_id_product_id",
            schema: "catalogue",
            table: "listing_revisions",
            columns: new[] { "brand_id", "product_id" },
            unique: true,
            filter: "status = 'submitted'");

        migrationBuilder.CreateIndex(
            name: "ix_listing_revisions_brand_id_product_id_number",
            schema: "catalogue",
            table: "listing_revisions",
            columns: new[] { "brand_id", "product_id", "number" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_listing_revisions_submitted_at_id",
            schema: "catalogue",
            table: "listing_revisions",
            columns: new[] { "submitted_at", "id" },
            filter: "status = 'submitted'");

        migrationBuilder.CreateIndex(
            name: "ix_revision_images_brand_id_product_id_image_id",
            schema: "catalogue",
            table: "revision_images",
            columns: new[] { "brand_id", "product_id", "image_id" });

        migrationBuilder.CreateIndex(
            name: "ix_revision_terms_term_id_term_version",
            schema: "catalogue",
            table: "revision_terms",
            columns: new[] { "term_id", "term_version" });

        migrationBuilder.CreateIndex(
            name: "ix_revision_variants_format",
            schema: "catalogue",
            table: "revision_variants",
            column: "format");

        migrationBuilder.CreateIndex(
            name: "ix_revision_variants_grind",
            schema: "catalogue",
            table: "revision_variants",
            column: "grind");

        // Submitted content never changes. A version and its approval only record what happens to them.
        migrationBuilder.Sql("""
            REVOKE UPDATE, DELETE, TRUNCATE ON catalogue.revision_variants, catalogue.revision_terms,
                catalogue.revision_images FROM business_app;
            REVOKE DELETE, TRUNCATE ON catalogue.listing_revisions, catalogue.listing_approvals FROM business_app;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "listing_approvals",
            schema: "catalogue");

        migrationBuilder.DropTable(
            name: "revision_images",
            schema: "catalogue");

        migrationBuilder.DropTable(
            name: "revision_terms",
            schema: "catalogue");

        migrationBuilder.DropTable(
            name: "revision_variants",
            schema: "catalogue");

        migrationBuilder.DropTable(
            name: "listing_revisions",
            schema: "catalogue");
    }
}
