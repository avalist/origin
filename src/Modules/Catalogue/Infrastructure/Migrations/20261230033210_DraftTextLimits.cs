using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Catalogue.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261230033210_DraftTextLimits : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_drafts_attributes",
            schema: "catalogue",
            table: "drafts");

        migrationBuilder.AlterColumn<string>(
            name: "title",
            schema: "catalogue",
            table: "drafts",
            type: "character varying(200)",
            maxLength: 200,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "text");

        migrationBuilder.AlterColumn<string>(
            name: "notes",
            schema: "catalogue",
            table: "drafts",
            type: "character varying(1000)",
            maxLength: 1000,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "description",
            schema: "catalogue",
            table: "drafts",
            type: "character varying(5000)",
            maxLength: 5000,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "claims",
            schema: "catalogue",
            table: "drafts",
            type: "character varying(2000)",
            maxLength: 2000,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<string>(
            name: "title",
            schema: "catalogue",
            table: "drafts",
            type: "text",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(200)",
            oldMaxLength: 200);

        migrationBuilder.AlterColumn<string>(
            name: "notes",
            schema: "catalogue",
            table: "drafts",
            type: "text",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(1000)",
            oldMaxLength: 1000,
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "description",
            schema: "catalogue",
            table: "drafts",
            type: "text",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(5000)",
            oldMaxLength: 5000,
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "claims",
            schema: "catalogue",
            table: "drafts",
            type: "text",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(2000)",
            oldMaxLength: 2000,
            oldNullable: true);

        migrationBuilder.CreateIndex(
            name: "ix_drafts_attributes",
            schema: "catalogue",
            table: "drafts",
            column: "attributes")
            .Annotation("Npgsql:IndexMethod", "gin");
    }
}
