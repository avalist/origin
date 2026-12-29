using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Notification.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261229100449_AddReviewNotices : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "ck_emails_one_kind",
            schema: "notification",
            table: "emails");

        migrationBuilder.AddColumn<Guid>(
            name: "brand_id",
            schema: "notification",
            table: "notices",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "owner_brand_id",
            schema: "notification",
            table: "emails",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "owner_template",
            schema: "notification",
            table: "emails",
            type: "character varying(64)",
            maxLength: 64,
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "source_event_id",
            schema: "notification",
            table: "emails",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "ix_emails_source_event_id",
            schema: "notification",
            table: "emails",
            column: "source_event_id",
            unique: true);

        migrationBuilder.AddCheckConstraint(
            name: "ck_emails_one_kind",
            schema: "notification",
            table: "emails",
            sql: "num_nonnulls(notice_id, invitation_id, owner_brand_id) = 1 AND (invitation_id IS NULL) = (issue_number IS NULL) AND (owner_brand_id IS NULL) = (owner_template IS NULL) AND (owner_brand_id IS NULL) = (source_event_id IS NULL)");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_emails_source_event_id",
            schema: "notification",
            table: "emails");

        migrationBuilder.DropCheckConstraint(
            name: "ck_emails_one_kind",
            schema: "notification",
            table: "emails");

        migrationBuilder.DropColumn(
            name: "brand_id",
            schema: "notification",
            table: "notices");

        migrationBuilder.DropColumn(
            name: "owner_brand_id",
            schema: "notification",
            table: "emails");

        migrationBuilder.DropColumn(
            name: "owner_template",
            schema: "notification",
            table: "emails");

        migrationBuilder.DropColumn(
            name: "source_event_id",
            schema: "notification",
            table: "emails");

        migrationBuilder.AddCheckConstraint(
            name: "ck_emails_one_kind",
            schema: "notification",
            table: "emails",
            sql: "(notice_id IS NOT NULL AND invitation_id IS NULL AND issue_number IS NULL) OR (notice_id IS NULL AND invitation_id IS NOT NULL AND issue_number IS NOT NULL)");
    }
}
