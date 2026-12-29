using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Seller.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261229082254_AddVerification : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "agreement_acceptances",
            schema: "seller",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                agreement_version = table.Column<int>(type: "integer", nullable: false),
                fingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                account_id = table.Column<Guid>(type: "uuid", nullable: false),
                accepted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_agreement_acceptances", x => x.id);
                table.UniqueConstraint("ak_agreement_acceptances_brand_id_id", x => new { x.brand_id, x.id });
                table.ForeignKey(
                    name: "fk_agreement_acceptances_brands_brand_id",
                    column: x => x.brand_id,
                    principalSchema: "seller",
                    principalTable: "brands",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "channels",
            schema: "seller",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                type = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                address = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                address_version = table.Column<int>(type: "integer", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                removed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_channels", x => x.id);
                table.UniqueConstraint("ak_channels_brand_id_id", x => new { x.brand_id, x.id });
                table.CheckConstraint("ck_channels_type", "type IN ('website', 'facebook', 'instagram', 'line', 'tiktok', 'shopee', 'lazada', 'other')");
                table.ForeignKey(
                    name: "fk_channels_brands_brand_id",
                    column: x => x.brand_id,
                    principalSchema: "seller",
                    principalTable: "brands",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "evidence_files",
            schema: "seller",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                object_key = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                content_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                size = table.Column<int>(type: "integer", nullable: false),
                sha256 = table.Column<byte[]>(type: "bytea", nullable: false),
                state = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                account_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                stored_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                removed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_evidence_files", x => x.id);
                table.UniqueConstraint("ak_evidence_files_brand_id_id", x => new { x.brand_id, x.id });
                table.CheckConstraint("ck_evidence_files_state", "state IN ('uploading', 'stored', 'removed')");
                table.CheckConstraint("ck_evidence_files_times", "(state = 'removed') = (removed_at IS NOT NULL) AND (state = 'removed' OR (state = 'stored') = (stored_at IS NOT NULL))");
                table.ForeignKey(
                    name: "fk_evidence_files_brands_brand_id",
                    column: x => x.brand_id,
                    principalSchema: "seller",
                    principalTable: "brands",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "submissions",
            schema: "seller",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                number = table.Column<int>(type: "integer", nullable: false),
                status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                seller_type = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: true),
                legal_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                registration_number = table.Column<string>(type: "character varying(13)", maxLength: 13, nullable: true),
                categories = table.Column<string[]>(type: "text[]", nullable: false),
                roles = table.Column<string[]>(type: "text[]", nullable: false),
                address_line = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                subdistrict = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                district = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                province = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                postal_code = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: true),
                full_address_is_public = table.Column<bool>(type: "boolean", nullable: false),
                contact_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                contact_email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                contact_phone = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                public_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                public_email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                public_phone = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                no_food_permit_reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                content_rights_confirmed = table.Column<bool>(type: "boolean", nullable: false),
                checklist_version = table.Column<int>(type: "integer", nullable: false),
                acceptance_id = table.Column<Guid>(type: "uuid", nullable: true),
                submitted_by = table.Column<Guid>(type: "uuid", nullable: true),
                submitted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                decided_by = table.Column<Guid>(type: "uuid", nullable: true),
                decided_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                decision_reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                version = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_submissions", x => x.id);
                table.UniqueConstraint("ak_submissions_brand_id_id", x => new { x.brand_id, x.id });
                table.CheckConstraint("ck_submissions_categories", "categories <@ ARRAY['coffee', 'tea', 'matcha', 'craft_chocolate']::text[]");
                table.CheckConstraint("ck_submissions_decided", "num_nonnulls(decided_at, decided_by) = CASE WHEN status IN ('draft', 'submitted') THEN 0 ELSE 2 END");
                table.CheckConstraint("ck_submissions_reason", "status NOT IN ('correction_required', 'rejected') OR decision_reason IS NOT NULL");
                table.CheckConstraint("ck_submissions_roles", "roles <@ ARRAY['maker', 'importer', 'reseller']::text[]");
                table.CheckConstraint("ck_submissions_seller_type", "seller_type IN ('person', 'company')");
                table.CheckConstraint("ck_submissions_status", "status IN ('draft', 'submitted', 'correction_required', 'rejected', 'approved')");
                table.CheckConstraint("ck_submissions_submitted", "num_nonnulls(submitted_at, submitted_by, acceptance_id) = CASE status WHEN 'draft' THEN 0 ELSE 3 END");
                table.ForeignKey(
                    name: "fk_submissions_agreement_acceptances_brand_id_acceptance_id",
                    columns: x => new { x.brand_id, x.acceptance_id },
                    principalSchema: "seller",
                    principalTable: "agreement_acceptances",
                    principalColumns: new[] { "brand_id", "id" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_submissions_brands_brand_id",
                    column: x => x.brand_id,
                    principalSchema: "seller",
                    principalTable: "brands",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "channel_checks",
            schema: "seller",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                channel_id = table.Column<Guid>(type: "uuid", nullable: false),
                address_version = table.Column<int>(type: "integer", nullable: false),
                code = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                submitted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                decided_by = table.Column<Guid>(type: "uuid", nullable: true),
                decided_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                found_at = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                refusal_reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                valid_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                withdrawn_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                withdrawn_by = table.Column<Guid>(type: "uuid", nullable: true),
                withdrawal_reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_channel_checks", x => x.id);
                table.UniqueConstraint("ak_channel_checks_brand_id_id", x => new { x.brand_id, x.id });
                table.CheckConstraint("ck_channel_checks_decided", "num_nonnulls(decided_at, decided_by) = CASE WHEN status IN ('verified', 'refused') THEN 2 ELSE 0 END");
                table.CheckConstraint("ck_channel_checks_refused", "(status = 'refused') = (refusal_reason IS NOT NULL)");
                table.CheckConstraint("ck_channel_checks_status", "status IN ('open', 'waiting', 'verified', 'refused', 'cancelled')");
                table.CheckConstraint("ck_channel_checks_submitted", "status = 'cancelled' OR (status = 'open') = (submitted_at IS NULL)");
                table.CheckConstraint("ck_channel_checks_verified", "num_nonnulls(found_at, valid_until) = CASE status WHEN 'verified' THEN 2 ELSE 0 END");
                table.CheckConstraint("ck_channel_checks_withdrawn", "num_nonnulls(withdrawn_at, withdrawn_by, withdrawal_reason) IN (0, CASE status WHEN 'verified' THEN 3 ELSE 0 END)");
                table.ForeignKey(
                    name: "fk_channel_checks_channels_brand_id_channel_id",
                    columns: x => new { x.brand_id, x.channel_id },
                    principalSchema: "seller",
                    principalTable: "channels",
                    principalColumns: new[] { "brand_id", "id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "approvals",
            schema: "seller",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                submission_id = table.Column<Guid>(type: "uuid", nullable: false),
                approved_by = table.Column<Guid>(type: "uuid", nullable: false),
                started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                valid_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ended_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                ended_by = table.Column<Guid>(type: "uuid", nullable: true),
                end_reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_approvals", x => x.id);
                table.UniqueConstraint("ak_approvals_brand_id_id", x => new { x.brand_id, x.id });
                table.CheckConstraint("ck_approvals_ended", "(ended_at IS NULL) = (ended_by IS NULL)");
                table.CheckConstraint("ck_approvals_valid_until", "valid_until > started_at");
                table.ForeignKey(
                    name: "fk_approvals_submissions_brand_id_submission_id",
                    columns: x => new { x.brand_id, x.submission_id },
                    principalSchema: "seller",
                    principalTable: "submissions",
                    principalColumns: new[] { "brand_id", "id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "submission_documents",
            schema: "seller",
            columns: table => new
            {
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                submission_id = table.Column<Guid>(type: "uuid", nullable: false),
                file_id = table.Column<Guid>(type: "uuid", nullable: false),
                type = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                expires_on = table.Column<DateOnly>(type: "date", nullable: true),
                never_expires = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_submission_documents", x => new { x.brand_id, x.submission_id, x.file_id });
                table.CheckConstraint("ck_submission_documents_expiry", "NOT never_expires OR expires_on IS NULL");
                table.CheckConstraint("ck_submission_documents_type", "type IN ('identity', 'premises', 'food_permit', 'content_rights')");
                table.ForeignKey(
                    name: "fk_submission_documents_evidence_files_brand_id_file_id",
                    columns: x => new { x.brand_id, x.file_id },
                    principalSchema: "seller",
                    principalTable: "evidence_files",
                    principalColumns: new[] { "brand_id", "id" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_submission_documents_submissions_brand_id_submission_id",
                    columns: x => new { x.brand_id, x.submission_id },
                    principalSchema: "seller",
                    principalTable: "submissions",
                    principalColumns: new[] { "brand_id", "id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_agreement_acceptances_brand_id_agreement_version_account_id",
            schema: "seller",
            table: "agreement_acceptances",
            columns: new[] { "brand_id", "agreement_version", "account_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_approvals_brand_id_submission_id",
            schema: "seller",
            table: "approvals",
            columns: new[] { "brand_id", "submission_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_approvals_current",
            schema: "seller",
            table: "approvals",
            column: "brand_id",
            unique: true,
            filter: "ended_at IS NULL");

        migrationBuilder.CreateIndex(
            name: "ix_channel_checks_in_progress",
            schema: "seller",
            table: "channel_checks",
            columns: new[] { "brand_id", "channel_id" },
            unique: true,
            filter: "status IN ('open', 'waiting')");

        migrationBuilder.CreateIndex(
            name: "ix_channel_checks_waiting",
            schema: "seller",
            table: "channel_checks",
            columns: new[] { "submitted_at", "id" },
            filter: "status = 'waiting'");

        migrationBuilder.CreateIndex(
            name: "ix_channels_address",
            schema: "seller",
            table: "channels",
            column: "address");

        migrationBuilder.CreateIndex(
            name: "ix_evidence_files_object_key",
            schema: "seller",
            table: "evidence_files",
            column: "object_key",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_submission_documents_brand_id_file_id",
            schema: "seller",
            table: "submission_documents",
            columns: new[] { "brand_id", "file_id" });

        migrationBuilder.CreateIndex(
            name: "ix_submissions_brand_id_acceptance_id",
            schema: "seller",
            table: "submissions",
            columns: new[] { "brand_id", "acceptance_id" });

        migrationBuilder.CreateIndex(
            name: "ix_submissions_brand_id_number",
            schema: "seller",
            table: "submissions",
            columns: new[] { "brand_id", "number" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_submissions_in_progress",
            schema: "seller",
            table: "submissions",
            column: "brand_id",
            unique: true,
            filter: "status IN ('draft', 'submitted')");

        migrationBuilder.CreateIndex(
            name: "ix_submissions_waiting",
            schema: "seller",
            table: "submissions",
            columns: new[] { "submitted_at", "id" },
            filter: "status = 'submitted'");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "approvals",
            schema: "seller");

        migrationBuilder.DropTable(
            name: "channel_checks",
            schema: "seller");

        migrationBuilder.DropTable(
            name: "submission_documents",
            schema: "seller");

        migrationBuilder.DropTable(
            name: "channels",
            schema: "seller");

        migrationBuilder.DropTable(
            name: "evidence_files",
            schema: "seller");

        migrationBuilder.DropTable(
            name: "submissions",
            schema: "seller");

        migrationBuilder.DropTable(
            name: "agreement_acceptances",
            schema: "seller");
    }
}
