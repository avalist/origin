using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Catalogue.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261229141550_DraftTasteProfile : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "notes",
            schema: "catalogue",
            table: "drafts",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "primary_taste",
            schema: "catalogue",
            table: "drafts",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "draft_tags",
            schema: "catalogue",
            columns: table => new
            {
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                product_id = table.Column<Guid>(type: "uuid", nullable: false),
                term_id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_draft_tags", x => new { x.brand_id, x.product_id, x.term_id });
                table.ForeignKey(
                    name: "fk_draft_tags_drafts_brand_id_product_id",
                    columns: x => new { x.brand_id, x.product_id },
                    principalSchema: "catalogue",
                    principalTable: "drafts",
                    principalColumns: new[] { "brand_id", "product_id" },
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_draft_tags_terms_term_id",
                    column: x => x.term_id,
                    principalSchema: "catalogue",
                    principalTable: "terms",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "draft_tastes",
            schema: "catalogue",
            columns: table => new
            {
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                product_id = table.Column<Guid>(type: "uuid", nullable: false),
                term_id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_draft_tastes", x => new { x.brand_id, x.product_id, x.term_id });
                table.ForeignKey(
                    name: "fk_draft_tastes_drafts_brand_id_product_id",
                    columns: x => new { x.brand_id, x.product_id },
                    principalSchema: "catalogue",
                    principalTable: "drafts",
                    principalColumns: new[] { "brand_id", "product_id" },
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_draft_tastes_terms_term_id",
                    column: x => x.term_id,
                    principalSchema: "catalogue",
                    principalTable: "terms",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_draft_tags_term_id",
            schema: "catalogue",
            table: "draft_tags",
            column: "term_id");

        migrationBuilder.CreateIndex(
            name: "ix_draft_tastes_term_id",
            schema: "catalogue",
            table: "draft_tastes",
            column: "term_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "draft_tags",
            schema: "catalogue");

        migrationBuilder.DropTable(
            name: "draft_tastes",
            schema: "catalogue");

        migrationBuilder.DropColumn(
            name: "notes",
            schema: "catalogue",
            table: "drafts");

        migrationBuilder.DropColumn(
            name: "primary_taste",
            schema: "catalogue",
            table: "drafts");
    }
}
