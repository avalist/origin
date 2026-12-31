using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Seller.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261231081141_LeanVerification : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Without an end, an approval that has run out would count again. Its end came with the approval, so the same
        // operator is named. The owner reads the reason.
        migrationBuilder.Sql("""
            UPDATE seller.approvals SET ended_at = valid_until, ended_by = approved_by,
                end_reason = 'การอนุมัติหมดอายุตามกติกาเดิม'
            WHERE ended_at IS NULL AND valid_until <= now();
            """);

        migrationBuilder.DropCheckConstraint(
            name: "ck_submissions_submitted",
            schema: "seller",
            table: "submissions");

        migrationBuilder.DropCheckConstraint(
            name: "ck_submission_documents_expiry",
            schema: "seller",
            table: "submission_documents");

        migrationBuilder.DropCheckConstraint(
            name: "ck_approvals_valid_until",
            schema: "seller",
            table: "approvals");

        migrationBuilder.DropColumn(
            name: "no_food_permit_reason",
            schema: "seller",
            table: "submissions");

        migrationBuilder.DropColumn(
            name: "expires_on",
            schema: "seller",
            table: "submission_documents");

        migrationBuilder.DropColumn(
            name: "never_expires",
            schema: "seller",
            table: "submission_documents");

        migrationBuilder.DropColumn(
            name: "valid_until",
            schema: "seller",
            table: "approvals");

        migrationBuilder.AlterColumn<int>(
            name: "checklist_version",
            schema: "seller",
            table: "submissions",
            type: "integer",
            nullable: true,
            oldClrType: typeof(int),
            oldType: "integer");

        // A draft now gets the number when it is submitted.
        migrationBuilder.Sql("UPDATE seller.submissions SET checklist_version = NULL WHERE status = 'draft';");

        migrationBuilder.AddCheckConstraint(
            name: "ck_submissions_submitted",
            schema: "seller",
            table: "submissions",
            sql: "num_nonnulls(submitted_at, submitted_by, acceptance_id, checklist_version) = CASE status WHEN 'draft' THEN 0 ELSE 4 END");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder) =>
        throw new NotSupportedException("The expiry dates were deleted. Delete the local data instead.");
}
