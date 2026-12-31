using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Seller.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261231070036_ChannelReviews : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(
            name: "address_version",
            schema: "seller",
            table: "channels",
            newName: "version");

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "decided_at",
            schema: "seller",
            table: "channels",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "decided_by",
            schema: "seller",
            table: "channels",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "decision_reason",
            schema: "seller",
            table: "channels",
            type: "character varying(1000)",
            maxLength: 1000,
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "review_at",
            schema: "seller",
            table: "channels",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "review_by",
            schema: "seller",
            table: "channels",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "review_cause",
            schema: "seller",
            table: "channels",
            type: "character varying(20)",
            maxLength: 20,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "review_reason",
            schema: "seller",
            table: "channels",
            type: "character varying(1000)",
            maxLength: 1000,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "status",
            schema: "seller",
            table: "channels",
            type: "character varying(16)",
            maxLength: 16,
            nullable: false,
            defaultValue: "live");

        migrationBuilder.CreateTable(
            name: "channel_open_reviews",
            schema: "seller",
            columns: table => new
            {
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                address = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_channel_open_reviews", x => new { x.brand_id, x.address });
                table.ForeignKey(
                    name: "fk_channel_open_reviews_brands_brand_id",
                    column: x => x.brand_id,
                    principalSchema: "seller",
                    principalTable: "brands",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        // Only the checks of the current address count. The first match decides: a check that waits, a verification that
        // is in force, a refusal or withdrawal, and the same address at another brand. Every other channel is live.
        // Removed channels stay as they are.
        migrationBuilder.Sql("""
            WITH found AS (
                SELECT c.brand_id, c.id, w.submitted_at, l.decided_by, l.decided_at, l.reason,
                    CASE
                        WHEN w.id IS NOT NULL THEN 'waiting'
                        WHEN EXISTS (
                            SELECT 1 FROM seller.channel_checks v
                            WHERE v.brand_id = c.brand_id AND v.channel_id = c.id AND v.address_version = c.version
                                AND v.status = 'verified' AND v.withdrawn_at IS NULL AND v.valid_until > now()) THEN 'verified'
                        WHEN l.reason IS NOT NULL THEN 'refused'
                        WHEN EXISTS (
                            SELECT 1 FROM seller.channels o
                            WHERE o.address = c.address AND o.brand_id <> c.brand_id AND o.removed_at IS NULL) THEN 'duplicate'
                    END AS state
                FROM seller.channels c
                LEFT JOIN seller.channel_checks w
                    ON w.brand_id = c.brand_id AND w.channel_id = c.id AND w.address_version = c.version AND w.status = 'waiting'
                LEFT JOIN LATERAL (
                    SELECT coalesce(d.withdrawn_by, d.decided_by) AS decided_by,
                        coalesce(d.withdrawn_at, d.decided_at) AS decided_at,
                        coalesce(d.withdrawal_reason, d.refusal_reason) AS reason
                    FROM seller.channel_checks d
                    WHERE d.brand_id = c.brand_id AND d.channel_id = c.id AND d.address_version = c.version
                        AND d.decided_at IS NOT NULL
                    ORDER BY coalesce(d.withdrawn_at, d.decided_at) DESC, d.id DESC LIMIT 1) l ON true
                WHERE c.removed_at IS NULL
            )
            UPDATE seller.channels c SET
                status = CASE f.state WHEN 'refused' THEN 'refused' ELSE 'review' END,
                review_cause = CASE f.state WHEN 'waiting' THEN 'open_review' WHEN 'duplicate' THEN 'duplicate_address' END,
                review_at = CASE f.state WHEN 'waiting' THEN f.submitted_at WHEN 'duplicate' THEN now() END,
                decided_by = CASE f.state WHEN 'refused' THEN f.decided_by END,
                decided_at = CASE f.state WHEN 'refused' THEN f.decided_at END,
                decision_reason = CASE f.state WHEN 'refused' THEN f.reason END
            FROM found f
            WHERE f.brand_id = c.brand_id AND f.id = c.id AND f.state IN ('waiting', 'refused', 'duplicate');

            INSERT INTO seller.channel_open_reviews (brand_id, address)
            SELECT DISTINCT brand_id, address FROM seller.channels WHERE status IN ('review', 'refused');
            """);

        migrationBuilder.DropTable(
            name: "channel_checks",
            schema: "seller");

        migrationBuilder.CreateIndex(
            name: "ix_channels_in_review",
            schema: "seller",
            table: "channels",
            columns: new[] { "review_at", "id" },
            filter: "status = 'review' AND removed_at IS NULL");

        migrationBuilder.AddCheckConstraint(
            name: "ck_channels_refused",
            schema: "seller",
            table: "channels",
            sql: "status <> 'refused' OR num_nonnulls(decided_by, decided_at, decision_reason) = 3");

        migrationBuilder.AddCheckConstraint(
            name: "ck_channels_review",
            schema: "seller",
            table: "channels",
            sql: "status <> 'review' OR num_nonnulls(review_cause, review_at) = 2");

        migrationBuilder.AddCheckConstraint(
            name: "ck_channels_review_cause",
            schema: "seller",
            table: "channels",
            sql: "review_cause IN ('open_review', 'duplicate_address', 'operator')");

        migrationBuilder.AddCheckConstraint(
            name: "ck_channels_status",
            schema: "seller",
            table: "channels",
            sql: "status IN ('live', 'review', 'refused')");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder) =>
        throw new NotSupportedException("The channel checks were deleted. Delete the local data instead.");
}
