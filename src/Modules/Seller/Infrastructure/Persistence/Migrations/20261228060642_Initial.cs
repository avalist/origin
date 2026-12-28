using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Seller.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261228060642_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "seller");

        migrationBuilder.CreateTable(
            name: "brands",
            schema: "seller",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                categories = table.Column<string[]>(type: "text[]", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                version = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_brands", x => x.id);
                table.CheckConstraint("ck_brands_categories", "cardinality(categories) > 0 AND categories <@ ARRAY['coffee', 'tea', 'matcha', 'craft_chocolate']::text[]");
                table.CheckConstraint("ck_brands_name", "char_length(name) > 0");
            });

        migrationBuilder.CreateTable(
            name: "outbox_messages",
            schema: "seller",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                type = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                payload = table.Column<string>(type: "jsonb", nullable: false),
                aggregate_id = table.Column<Guid>(type: "uuid", nullable: false),
                aggregate_version = table.Column<int>(type: "integer", nullable: false),
                occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                recovery_period = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                trace_parent = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                attempts = table.Column<int>(type: "integer", nullable: false),
                next_attempt_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                lease_id = table.Column<Guid>(type: "uuid", nullable: true),
                lease_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                processed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                failed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                error_code = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_outbox_messages", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "invitations",
            schema: "seller",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                role = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                normalized_email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                rights = table.Column<string[]>(type: "text[]", nullable: false),
                issue_number = table.Column<int>(type: "integer", nullable: false),
                token_hash = table.Column<byte[]>(type: "bytea", nullable: false),
                encrypted_token = table.Column<string>(type: "text", nullable: true),
                expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                invited_by = table.Column<Guid>(type: "uuid", nullable: false),
                reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ended_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_invitations", x => x.id);
                table.UniqueConstraint("ak_invitations_brand_id_id", x => new { x.brand_id, x.id });
                table.CheckConstraint("ck_invitations_rights", "rights <@ ARRAY['products.manage', 'storefront.manage', 'complaints.reply', 'reports.read', 'evidence.access']::text[]");
                table.CheckConstraint("ck_invitations_role", "role IN ('owner', 'staff')");
                table.CheckConstraint("ck_invitations_status", "status IN ('pending', 'accepted', 'revoked')");
                table.ForeignKey(
                    name: "fk_invitations_brands_brand_id",
                    column: x => x.brand_id,
                    principalSchema: "seller",
                    principalTable: "brands",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "memberships",
            schema: "seller",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                account_id = table.Column<Guid>(type: "uuid", nullable: false),
                role = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ended_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                ended_by = table.Column<Guid>(type: "uuid", nullable: true),
                version = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_memberships", x => x.id);
                table.UniqueConstraint("ak_memberships_brand_id_id", x => new { x.brand_id, x.id });
                table.CheckConstraint("ck_memberships_role", "role IN ('owner', 'staff')");
                table.ForeignKey(
                    name: "fk_memberships_brands_brand_id",
                    column: x => x.brand_id,
                    principalSchema: "seller",
                    principalTable: "brands",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "invitation_sends",
            schema: "seller",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                invitation_id = table.Column<Guid>(type: "uuid", nullable: false),
                issue_number = table.Column<int>(type: "integer", nullable: false),
                sent_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_invitation_sends", x => x.id);
                table.UniqueConstraint("ak_invitation_sends_brand_id_id", x => new { x.brand_id, x.id });
                table.ForeignKey(
                    name: "fk_invitation_sends_invitations_brand_id_invitation_id",
                    columns: x => new { x.brand_id, x.invitation_id },
                    principalSchema: "seller",
                    principalTable: "invitations",
                    principalColumns: new[] { "brand_id", "id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "membership_rights",
            schema: "seller",
            columns: table => new
            {
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                membership_id = table.Column<Guid>(type: "uuid", nullable: false),
                right = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_membership_rights", x => new { x.brand_id, x.membership_id, x.right });
                table.CheckConstraint("ck_membership_rights_right", "\"right\" IN ('products.manage', 'storefront.manage', 'complaints.reply', 'reports.read', 'evidence.access')");
                table.ForeignKey(
                    name: "fk_membership_rights_memberships_brand_id_membership_id",
                    columns: x => new { x.brand_id, x.membership_id },
                    principalSchema: "seller",
                    principalTable: "memberships",
                    principalColumns: new[] { "brand_id", "id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_brands_created_at_id",
            schema: "seller",
            table: "brands",
            columns: new[] { "created_at", "id" });

        migrationBuilder.CreateIndex(
            name: "ix_invitation_sends_brand_id_invitation_id_issue_number",
            schema: "seller",
            table: "invitation_sends",
            columns: new[] { "brand_id", "invitation_id", "issue_number" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_invitation_sends_brand_id_sent_at",
            schema: "seller",
            table: "invitation_sends",
            columns: new[] { "brand_id", "sent_at" });

        migrationBuilder.CreateIndex(
            name: "ix_invitations_pending_email",
            schema: "seller",
            table: "invitations",
            columns: new[] { "brand_id", "normalized_email" },
            unique: true,
            filter: "status = 'pending'");

        migrationBuilder.CreateIndex(
            name: "ix_invitations_pending_owner",
            schema: "seller",
            table: "invitations",
            column: "brand_id",
            unique: true,
            filter: "status = 'pending' AND role = 'owner'");

        migrationBuilder.CreateIndex(
            name: "ix_invitations_token_hash",
            schema: "seller",
            table: "invitations",
            column: "token_hash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_memberships_active_account",
            schema: "seller",
            table: "memberships",
            column: "account_id",
            unique: true,
            filter: "ended_at IS NULL");

        migrationBuilder.CreateIndex(
            name: "ix_memberships_active_owner",
            schema: "seller",
            table: "memberships",
            column: "brand_id",
            unique: true,
            filter: "ended_at IS NULL AND role = 'owner'");

        migrationBuilder.CreateIndex(
            name: "ix_outbox_messages_waiting",
            schema: "seller",
            table: "outbox_messages",
            column: "next_attempt_at",
            filter: "processed_at IS NULL AND failed_at IS NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "invitation_sends",
            schema: "seller");

        migrationBuilder.DropTable(
            name: "membership_rights",
            schema: "seller");

        migrationBuilder.DropTable(
            name: "outbox_messages",
            schema: "seller");

        migrationBuilder.DropTable(
            name: "invitations",
            schema: "seller");

        migrationBuilder.DropTable(
            name: "memberships",
            schema: "seller");

        migrationBuilder.DropTable(
            name: "brands",
            schema: "seller");
    }
}
