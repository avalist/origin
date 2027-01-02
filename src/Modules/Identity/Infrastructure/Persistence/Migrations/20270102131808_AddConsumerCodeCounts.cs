using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Identity.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20270102131808_AddConsumerCodeCounts : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "consumer_address_keys",
            schema: "identity",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false),
                protected_key = table.Column<byte[]>(type: "bytea", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_consumer_address_keys", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "consumer_code_counts",
            schema: "identity",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                address_hash = table.Column<byte[]>(type: "bytea", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_consumer_code_counts", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "ix_consumer_code_counts_address_hash_created_at",
            schema: "identity",
            table: "consumer_code_counts",
            columns: new[] { "address_hash", "created_at" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "consumer_address_keys",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "consumer_code_counts",
            schema: "identity");
    }
}
