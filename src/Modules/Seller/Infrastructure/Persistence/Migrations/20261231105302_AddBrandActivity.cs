using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Seller.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261231105302_AddBrandActivity : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateOnly>(
            name: "last_active_on",
            schema: "seller",
            table: "brands",
            type: "date",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "last_active_on",
            schema: "seller",
            table: "brands");
    }
}
