using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Content.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261230150442_ContentAsJson : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // The content of these versions is in the CMS database, which this login cannot read. Only synthetic drafts
        // existed. The image library stays.
        migrationBuilder.Sql("""
            DELETE FROM content.outbox_messages WHERE processed_at IS NULL
                AND type IN ('content.storefront_publish_requested.v1', 'content.storefront_publish_overdue.v1');
            UPDATE content.storefronts SET current_version_id = NULL, acknowledged_publication_id = NULL;
            DELETE FROM content.publications;
            DELETE FROM content.version_images;
            DELETE FROM content.storefront_versions;
            DELETE FROM content.storefronts;
            """);

        migrationBuilder.DropColumn(
            name: "document_id",
            schema: "content",
            table: "storefronts");

        migrationBuilder.DropColumn(
            name: "cms_version_id",
            schema: "content",
            table: "storefront_versions");

        migrationBuilder.AddColumn<string>(
            name: "content",
            schema: "content",
            table: "storefront_versions",
            type: "jsonb",
            nullable: false);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "content",
            schema: "content",
            table: "storefront_versions");

        migrationBuilder.AddColumn<Guid>(
            name: "document_id",
            schema: "content",
            table: "storefronts",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "cms_version_id",
            schema: "content",
            table: "storefront_versions",
            type: "uuid",
            nullable: false,
            defaultValue: Guid.Empty);
    }
}
