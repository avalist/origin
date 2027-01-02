using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Campaigns.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20270102070126_SeasonalCampaigns : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "ck_campaigns_type",
            schema: "campaigns",
            table: "campaigns");

        migrationBuilder.AddColumn<Guid>(
            name: "season_id",
            schema: "campaigns",
            table: "campaigns",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "ix_campaigns_brand_season",
            schema: "campaigns",
            table: "campaigns",
            columns: new[] { "brand_id", "season_id" },
            unique: true,
            filter: "status NOT IN ('refused', 'cancelled', 'stopped')");

        migrationBuilder.CreateIndex(
            name: "ix_campaigns_season_id",
            schema: "campaigns",
            table: "campaigns",
            column: "season_id");

        migrationBuilder.AddCheckConstraint(
            name: "ck_campaigns_season",
            schema: "campaigns",
            table: "campaigns",
            sql: "(type = 'seasonal_collection') = (season_id IS NOT NULL)");

        migrationBuilder.AddCheckConstraint(
            name: "ck_campaigns_type",
            schema: "campaigns",
            table: "campaigns",
            sql: "type IN ('product_launch', 'featured_product', 'brand_spotlight', 'seasonal_collection')");

        migrationBuilder.AddForeignKey(
            name: "fk_campaigns_seasons_season_id",
            schema: "campaigns",
            table: "campaigns",
            column: "season_id",
            principalSchema: "campaigns",
            principalTable: "seasons",
            principalColumn: "id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "fk_campaigns_seasons_season_id",
            schema: "campaigns",
            table: "campaigns");

        migrationBuilder.DropIndex(
            name: "ix_campaigns_brand_season",
            schema: "campaigns",
            table: "campaigns");

        migrationBuilder.DropIndex(
            name: "ix_campaigns_season_id",
            schema: "campaigns",
            table: "campaigns");

        migrationBuilder.DropCheckConstraint(
            name: "ck_campaigns_season",
            schema: "campaigns",
            table: "campaigns");

        migrationBuilder.DropCheckConstraint(
            name: "ck_campaigns_type",
            schema: "campaigns",
            table: "campaigns");

        migrationBuilder.DropColumn(
            name: "season_id",
            schema: "campaigns",
            table: "campaigns");

        migrationBuilder.AddCheckConstraint(
            name: "ck_campaigns_type",
            schema: "campaigns",
            table: "campaigns",
            sql: "type IN ('product_launch', 'featured_product', 'brand_spotlight')");
    }
}
