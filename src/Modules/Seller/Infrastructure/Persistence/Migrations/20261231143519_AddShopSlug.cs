using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Seller.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261231143519_AddShopSlug : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "slug",
            schema: "seller",
            table: "brands",
            type: "text",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "ix_brands_slug",
            schema: "seller",
            table: "brands",
            column: "slug",
            unique: true);

        migrationBuilder.AddCheckConstraint(
            name: "ck_brands_slug",
            schema: "seller",
            table: "brands",
            sql: "char_length(slug) BETWEEN 3 AND 40 AND slug ~ '^[a-z0-9]+(-[a-z0-9]+)*$' AND slug ~ '[a-z]'");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_brands_slug",
            schema: "seller",
            table: "brands");

        migrationBuilder.DropCheckConstraint(
            name: "ck_brands_slug",
            schema: "seller",
            table: "brands");

        migrationBuilder.DropColumn(
            name: "slug",
            schema: "seller",
            table: "brands");
    }
}
