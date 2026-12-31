using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Catalogue.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261231061933_ListingPublishing : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_listing_revisions_brand_id_product_id",
            schema: "catalogue",
            table: "listing_revisions");

        migrationBuilder.DropIndex(
            name: "ix_listing_revisions_submitted_at_id",
            schema: "catalogue",
            table: "listing_revisions");

        migrationBuilder.DropCheckConstraint(
            name: "ck_listing_revisions_status",
            schema: "catalogue",
            table: "listing_revisions");

        migrationBuilder.RenameColumn(
            name: "recalled_by",
            schema: "catalogue",
            table: "listing_revisions",
            newName: "unpublished_by");

        migrationBuilder.RenameColumn(
            name: "recalled_at",
            schema: "catalogue",
            table: "listing_revisions",
            newName: "unpublished_at");

        migrationBuilder.AddColumn<bool>(
            name: "needs_review",
            schema: "catalogue",
            table: "listing_revisions",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "passed_at",
            schema: "catalogue",
            table: "listing_revisions",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "review_at",
            schema: "catalogue",
            table: "listing_revisions",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "review_by",
            schema: "catalogue",
            table: "listing_revisions",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "review_cause",
            schema: "catalogue",
            table: "listing_revisions",
            type: "character varying(40)",
            maxLength: 40,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "review_reason",
            schema: "catalogue",
            table: "listing_revisions",
            type: "character varying(1000)",
            maxLength: 1000,
            nullable: true);

        // Every product keeps one version that is not replaced: the newest, or the newest with an approval that still
        // counts if the newest was approved or recalled. Without such an approval the product is unpublished, and needs
        // a review unless its approval only expired.
        migrationBuilder.Sql("""
            WITH versions AS (
                SELECT r.brand_id, r.product_id, r.id, r.number, r.status, a.started_at, a.ended_at,
                    first_value(r.number) OVER newest AS newest_number,
                    first_value(r.status) OVER newest AS newest_status,
                    max(r.number) FILTER (WHERE a.ended_at IS NULL AND a.valid_until > now())
                        OVER (PARTITION BY r.brand_id, r.product_id) AS counting_number
                FROM catalogue.listing_revisions r
                LEFT JOIN catalogue.listing_approvals a
                    ON a.brand_id = r.brand_id AND a.product_id = r.product_id AND a.revision_id = r.id
                WINDOW newest AS (PARTITION BY r.brand_id, r.product_id ORDER BY r.number DESC)
            ), mapped AS (
                SELECT *, CASE
                    WHEN number = newest_number AND status = 'submitted' THEN 'review'
                    WHEN number = newest_number AND status IN ('rejected', 'correction_required') THEN 'refused'
                    WHEN newest_status IN ('recalled', 'approved') AND number = counting_number THEN 'published'
                    WHEN number = newest_number AND counting_number IS NULL THEN 'unpublished'
                    ELSE 'replaced' END AS new_status
                FROM versions
            )
            UPDATE catalogue.listing_revisions r SET
                status = m.new_status,
                needs_review = m.new_status IN ('review', 'refused')
                    OR (m.new_status = 'unpublished' AND NOT (m.status = 'approved' AND m.ended_at IS NULL)),
                review_cause = CASE WHEN m.new_status = 'review' THEN 'open_review' END,
                review_at = CASE WHEN m.new_status = 'review' THEN r.submitted_at END,
                passed_at = m.started_at,
                unpublished_by = CASE WHEN m.new_status = 'unpublished' THEN r.unpublished_by END,
                unpublished_at = CASE WHEN m.new_status = 'unpublished' THEN r.unpublished_at END
            FROM mapped m
            WHERE r.brand_id = m.brand_id AND r.product_id = m.product_id AND r.id = m.id;
            """);

        migrationBuilder.DropTable(
            name: "listing_approvals",
            schema: "catalogue");

        migrationBuilder.CreateIndex(
            name: "ix_listing_revisions_brand_id_product_id",
            schema: "catalogue",
            table: "listing_revisions",
            columns: new[] { "brand_id", "product_id" },
            unique: true,
            filter: "status IN ('published', 'review')");

        migrationBuilder.CreateIndex(
            name: "ix_listing_revisions_submitted_at_id",
            schema: "catalogue",
            table: "listing_revisions",
            columns: new[] { "submitted_at", "id" },
            filter: "status = 'review'");

        migrationBuilder.AddCheckConstraint(
            name: "ck_listing_revisions_review_cause",
            schema: "catalogue",
            table: "listing_revisions",
            sql: "review_cause IN ('first_product', 'open_review', 'operator')");

        migrationBuilder.AddCheckConstraint(
            name: "ck_listing_revisions_status",
            schema: "catalogue",
            table: "listing_revisions",
            sql: "status IN ('published', 'review', 'refused', 'unpublished', 'replaced')");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder) =>
        throw new NotSupportedException("The approvals were deleted. Delete the local data instead.");
}
