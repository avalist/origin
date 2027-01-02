using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Seller.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20270102152953_EnforceUpdates : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_enforcement_actions_active",
            schema: "seller",
            table: "enforcement_actions");

        migrationBuilder.DropCheckConstraint(
            name: "ck_enforcement_actions_target",
            schema: "seller",
            table: "enforcement_actions");

        migrationBuilder.AddColumn<Guid>(
            name: "update_id",
            schema: "seller",
            table: "enforcement_actions",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "update_text",
            schema: "seller",
            table: "enforcement_actions",
            type: "character varying(500)",
            maxLength: 500,
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "ix_enforcement_actions_active",
            schema: "seller",
            table: "enforcement_actions",
            columns: new[] { "brand_id", "kind", "target", "product_id", "update_id" },
            unique: true,
            filter: "lifted_at IS NULL AND kind <> 'warning'")
            .Annotation("Npgsql:NullsDistinct", false);

        migrationBuilder.AddCheckConstraint(
            name: "ck_enforcement_actions_target",
            schema: "seller",
            table: "enforcement_actions",
            sql: "target IN ('brand', 'product', 'storefront', 'update')");

        migrationBuilder.AddCheckConstraint(
            name: "ck_enforcement_actions_update",
            schema: "seller",
            table: "enforcement_actions",
            sql: "num_nonnulls(update_id, update_text) = CASE target WHEN 'update' THEN 2 ELSE 0 END");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // The earlier tables cannot describe them.
        migrationBuilder.Sql("DELETE FROM seller.enforcement_actions WHERE target = 'update';");

        migrationBuilder.DropIndex(
            name: "ix_enforcement_actions_active",
            schema: "seller",
            table: "enforcement_actions");

        migrationBuilder.DropCheckConstraint(
            name: "ck_enforcement_actions_target",
            schema: "seller",
            table: "enforcement_actions");

        migrationBuilder.DropCheckConstraint(
            name: "ck_enforcement_actions_update",
            schema: "seller",
            table: "enforcement_actions");

        migrationBuilder.DropColumn(
            name: "update_id",
            schema: "seller",
            table: "enforcement_actions");

        migrationBuilder.DropColumn(
            name: "update_text",
            schema: "seller",
            table: "enforcement_actions");

        migrationBuilder.CreateIndex(
            name: "ix_enforcement_actions_active",
            schema: "seller",
            table: "enforcement_actions",
            columns: new[] { "brand_id", "kind", "target", "product_id" },
            unique: true,
            filter: "lifted_at IS NULL AND kind <> 'warning'")
            .Annotation("Npgsql:NullsDistinct", false);

        migrationBuilder.AddCheckConstraint(
            name: "ck_enforcement_actions_target",
            schema: "seller",
            table: "enforcement_actions",
            sql: "target IN ('brand', 'product', 'storefront')");
    }
}
