using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Notification.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261230062203_AddListingNotices : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "product_id",
            schema: "notification",
            table: "notices",
            type: "uuid",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "product_id",
            schema: "notification",
            table: "notices");
    }
}
