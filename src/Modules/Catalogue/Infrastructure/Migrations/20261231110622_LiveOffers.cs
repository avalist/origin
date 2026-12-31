using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Catalogue.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261231110622_LiveOffers : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "offers_version",
            schema: "catalogue",
            table: "listing_revisions",
            type: "integer",
            nullable: false,
            defaultValue: 1);

        migrationBuilder.CreateTable(
            name: "revision_offers",
            schema: "catalogue",
            columns: table => new
            {
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                product_id = table.Column<Guid>(type: "uuid", nullable: false),
                revision_id = table.Column<Guid>(type: "uuid", nullable: false),
                variant_id = table.Column<Guid>(type: "uuid", nullable: false),
                satang = table.Column<long>(type: "bigint", nullable: false),
                availability = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_revision_offers", x => new { x.brand_id, x.product_id, x.revision_id, x.variant_id });
                table.CheckConstraint("ck_revision_offers_availability", "availability IN ('available', 'coming_soon', 'sold_out', 'discontinued')");
                table.CheckConstraint("ck_revision_offers_positive", "satang > 0");
                table.ForeignKey(
                    name: "fk_revision_offers_revision_variants_brand_id_product_id_revis",
                    columns: x => new { x.brand_id, x.product_id, x.revision_id, x.variant_id },
                    principalSchema: "catalogue",
                    principalTable: "revision_variants",
                    principalColumns: new[] { "brand_id", "product_id", "revision_id", "id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.Sql("""
            REVOKE UPDATE, DELETE, TRUNCATE ON catalogue.revision_offers FROM business_app;
            GRANT UPDATE (satang, availability) ON catalogue.revision_offers TO business_app;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "revision_offers",
            schema: "catalogue");

        migrationBuilder.DropColumn(
            name: "offers_version",
            schema: "catalogue",
            table: "listing_revisions");
    }
}
