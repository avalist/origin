using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Notification.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261228081615_AddInvitationEmails : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<Guid>(
            name: "notice_id",
            schema: "notification",
            table: "emails",
            type: "uuid",
            nullable: true,
            oldClrType: typeof(Guid),
            oldType: "uuid");

        migrationBuilder.AddColumn<Guid>(
            name: "invitation_id",
            schema: "notification",
            table: "emails",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "issue_number",
            schema: "notification",
            table: "emails",
            type: "integer",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "ix_emails_invitation_id_issue_number",
            schema: "notification",
            table: "emails",
            columns: new[] { "invitation_id", "issue_number" },
            unique: true);

        migrationBuilder.AddCheckConstraint(
            name: "ck_emails_one_kind",
            schema: "notification",
            table: "emails",
            sql: "(notice_id IS NOT NULL AND invitation_id IS NULL AND issue_number IS NULL) OR (notice_id IS NULL AND invitation_id IS NOT NULL AND issue_number IS NOT NULL)");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_emails_invitation_id_issue_number",
            schema: "notification",
            table: "emails");

        migrationBuilder.DropCheckConstraint(
            name: "ck_emails_one_kind",
            schema: "notification",
            table: "emails");

        migrationBuilder.DropColumn(
            name: "invitation_id",
            schema: "notification",
            table: "emails");

        migrationBuilder.DropColumn(
            name: "issue_number",
            schema: "notification",
            table: "emails");

        migrationBuilder.AlterColumn<Guid>(
            name: "notice_id",
            schema: "notification",
            table: "emails",
            type: "uuid",
            nullable: false,
            defaultValue: Guid.Empty,
            oldClrType: typeof(Guid),
            oldType: "uuid",
            oldNullable: true);
    }
}
