using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Seller.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261231092020_AddEnforcement : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "enforcement_actions",
            schema: "seller",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                target = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                product_id = table.Column<Guid>(type: "uuid", nullable: true),
                product_title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                note = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                lifted_by = table.Column<Guid>(type: "uuid", nullable: true),
                lifted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                lift_reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_enforcement_actions", x => x.id);
                table.CheckConstraint("ck_enforcement_actions_kind", "kind IN ('warning', 'restriction', 'termination')");
                table.CheckConstraint("ck_enforcement_actions_lifted", "num_nonnulls(lifted_by, lifted_at, lift_reason) IN (0, 3) AND (kind <> 'warning' OR lifted_at IS NULL)");
                table.CheckConstraint("ck_enforcement_actions_product", "num_nonnulls(product_id, product_title) = CASE target WHEN 'product' THEN 2 ELSE 0 END");
                table.CheckConstraint("ck_enforcement_actions_target", "target IN ('brand', 'product', 'storefront')");
                table.CheckConstraint("ck_enforcement_actions_termination", "kind <> 'termination' OR target = 'brand'");
                table.ForeignKey(
                    name: "fk_enforcement_actions_brands_brand_id",
                    column: x => x.brand_id,
                    principalSchema: "seller",
                    principalTable: "brands",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_enforcement_actions_active",
            schema: "seller",
            table: "enforcement_actions",
            columns: new[] { "brand_id", "kind", "target", "product_id" },
            unique: true,
            filter: "lifted_at IS NULL AND kind <> 'warning'")
            .Annotation("Npgsql:NullsDistinct", false);

        // What was recorded stays as it was. Only lifting adds to it.
        migrationBuilder.Sql("""
            REVOKE UPDATE, DELETE, TRUNCATE ON seller.enforcement_actions FROM business_app;
            GRANT UPDATE (lifted_by, lifted_at, lift_reason) ON seller.enforcement_actions TO business_app;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "enforcement_actions",
            schema: "seller");
    }
}
