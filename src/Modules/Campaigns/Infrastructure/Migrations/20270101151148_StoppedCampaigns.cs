using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Campaigns.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20270101151148_StoppedCampaigns : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "ck_campaigns_status",
            schema: "campaigns",
            table: "campaigns");

        migrationBuilder.AddCheckConstraint(
            name: "ck_campaigns_status",
            schema: "campaigns",
            table: "campaigns",
            sql: "status IN ('draft', 'submitted', 'returned', 'taken_back', 'approved', 'refused', 'cancelled', 'stopped')");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "ck_campaigns_status",
            schema: "campaigns",
            table: "campaigns");

        migrationBuilder.AddCheckConstraint(
            name: "ck_campaigns_status",
            schema: "campaigns",
            table: "campaigns",
            sql: "status IN ('draft', 'submitted', 'returned', 'taken_back', 'approved', 'refused', 'cancelled')");
    }
}
