using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Catalogue.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20270102155417_Restocks : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "off_sale_since",
            schema: "catalogue",
            table: "products",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "on_sale",
            schema: "catalogue",
            table: "products",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.CreateTable(
            name: "restocks",
            schema: "catalogue",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                product_id = table.Column<Guid>(type: "uuid", nullable: false),
                occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_restocks", x => x.id);
                table.ForeignKey(
                    name: "fk_restocks_products_brand_id_product_id",
                    columns: x => new { x.brand_id, x.product_id },
                    principalSchema: "catalogue",
                    principalTable: "products",
                    principalColumns: new[] { "brand_id", "id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_restocks_brand_id_occurred_at_id",
            schema: "catalogue",
            table: "restocks",
            columns: new[] { "brand_id", "occurred_at", "id" });

        migrationBuilder.CreateIndex(
            name: "ix_restocks_brand_id_product_id",
            schema: "catalogue",
            table: "restocks",
            columns: new[] { "brand_id", "product_id" });

        // From the live values of each published version. A product that is sold out now has no date, so it gives no news
        // the next time. Nobody can change a restock afterwards.
        migrationBuilder.Sql("""
            UPDATE catalogue.products p SET on_sale = true
            FROM catalogue.listing_revisions r
            JOIN catalogue.revision_variants v
                ON v.brand_id = r.brand_id AND v.product_id = r.product_id AND v.revision_id = r.id
            LEFT JOIN catalogue.revision_offers o ON o.brand_id = v.brand_id AND o.product_id = v.product_id
                AND o.revision_id = v.revision_id AND o.variant_id = v.id
            WHERE r.brand_id = p.brand_id AND r.product_id = p.id AND r.status = 'published'
                AND coalesce(o.availability, v.availability) = 'available';

            REVOKE UPDATE, DELETE, TRUNCATE ON catalogue.restocks FROM business_app;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "restocks",
            schema: "catalogue");

        migrationBuilder.DropColumn(
            name: "off_sale_since",
            schema: "catalogue",
            table: "products");

        migrationBuilder.DropColumn(
            name: "on_sale",
            schema: "catalogue",
            table: "products");
    }
}
