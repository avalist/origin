using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Catalogue.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261229140636_ProductVariants : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "variants",
            schema: "catalogue",
            columns: table => new
            {
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                product_id = table.Column<Guid>(type: "uuid", nullable: false),
                id = table.Column<Guid>(type: "uuid", nullable: false),
                grams = table.Column<int>(type: "integer", nullable: false),
                format = table.Column<Guid>(type: "uuid", nullable: false),
                grind = table.Column<Guid>(type: "uuid", nullable: true),
                satang = table.Column<long>(type: "bigint", nullable: false),
                availability = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_variants", x => new { x.brand_id, x.product_id, x.id });
                table.CheckConstraint("ck_variants_availability", "availability IN ('available', 'coming_soon', 'sold_out', 'discontinued')");
                table.CheckConstraint("ck_variants_positive", "grams > 0 AND satang > 0");
                table.ForeignKey(
                    name: "fk_variants_drafts_brand_id_product_id",
                    columns: x => new { x.brand_id, x.product_id },
                    principalSchema: "catalogue",
                    principalTable: "drafts",
                    principalColumns: new[] { "brand_id", "product_id" },
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_variants_terms_format",
                    column: x => x.format,
                    principalSchema: "catalogue",
                    principalTable: "terms",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_variants_terms_grind",
                    column: x => x.grind,
                    principalSchema: "catalogue",
                    principalTable: "terms",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_variants_brand_id_product_id_grams_format_grind",
            schema: "catalogue",
            table: "variants",
            columns: new[] { "brand_id", "product_id", "grams", "format", "grind" },
            unique: true)
            .Annotation("Npgsql:NullsDistinct", false);

        migrationBuilder.CreateIndex(
            name: "ix_variants_format",
            schema: "catalogue",
            table: "variants",
            column: "format");

        migrationBuilder.CreateIndex(
            name: "ix_variants_grind",
            schema: "catalogue",
            table: "variants",
            column: "grind");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "variants",
            schema: "catalogue");
    }
}
