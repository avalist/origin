using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Notification.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20270102092024_AddConsumerEmails : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "ck_emails_one_kind",
            schema: "notification",
            table: "emails");

        migrationBuilder.AddColumn<Guid>(
            name: "consumer_mail_id",
            schema: "notification",
            table: "emails",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "ix_emails_consumer_mail_id",
            schema: "notification",
            table: "emails",
            column: "consumer_mail_id",
            unique: true);

        migrationBuilder.AddCheckConstraint(
            name: "ck_emails_one_kind",
            schema: "notification",
            table: "emails",
            sql: "num_nonnulls(notice_id, invitation_id, owner_brand_id, consumer_mail_id) = 1 AND (invitation_id IS NULL) = (issue_number IS NULL) AND (owner_brand_id IS NULL) = (owner_template IS NULL) AND (owner_brand_id IS NULL) = (source_event_id IS NULL)");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_emails_consumer_mail_id",
            schema: "notification",
            table: "emails");

        migrationBuilder.DropCheckConstraint(
            name: "ck_emails_one_kind",
            schema: "notification",
            table: "emails");

        migrationBuilder.DropColumn(
            name: "consumer_mail_id",
            schema: "notification",
            table: "emails");

        migrationBuilder.AddCheckConstraint(
            name: "ck_emails_one_kind",
            schema: "notification",
            table: "emails",
            sql: "num_nonnulls(notice_id, invitation_id, owner_brand_id) = 1 AND (invitation_id IS NULL) = (issue_number IS NULL) AND (owner_brand_id IS NULL) = (owner_template IS NULL) AND (owner_brand_id IS NULL) = (source_event_id IS NULL)");
    }
}
