using Microsoft.EntityFrameworkCore;
using Origin.Modules.Catalogue.Domain;

namespace Origin.Modules.Catalogue.Infrastructure;

internal static class ListingMapping
{
    /// <summary>The title in the form that searches are compared with.</summary>
    public const string SearchTitle = "SearchTitle";

    /// <summary>The tasting notes in the form that searches are compared with.</summary>
    public const string SearchNotes = "SearchNotes";

    /// <summary>Published versions. The migrations also take away the right to change content.</summary>
    public static void MapListings(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ListingRevision>(revision =>
        {
            revision.ToTable("listing_revisions", table =>
            {
                table.HasCheckConstraint("ck_listing_revisions_status",
                    "status IN ('published', 'review', 'refused', 'unpublished', 'replaced')");
                table.HasCheckConstraint("ck_listing_revisions_review_cause",
                    "review_cause IN ('first_product', 'open_review', 'operator')");
            });
            revision.HasKey(row => new { row.BrandId, row.ProductId, row.Id });
            revision.HasOne<Product>().WithMany().HasForeignKey(row => new { row.BrandId, row.ProductId })
                .OnDelete(DeleteBehavior.Restrict);
            revision.Property(row => row.Version).IsConcurrencyToken();
            revision.Property(row => row.Status).HasMaxLength(TaxonomySchema.CodeLength);
            revision.Property(row => row.Category).HasMaxLength(TaxonomySchema.CodeLength);
            revision.Property(row => row.Title).HasMaxLength(ProductDraft.TitleLength);
            revision.Property(row => row.Description).HasMaxLength(ProductDraft.DescriptionLength);
            revision.Property(row => row.Claims).HasMaxLength(ProductDraft.ClaimsLength);
            revision.Property(row => row.Notes).HasMaxLength(ProductDraft.NotesLength);
            revision.Property(row => row.ReviewCause).HasMaxLength(TaxonomySchema.CodeLength);
            revision.Property(row => row.ReviewReason).HasMaxLength(ListingRevision.ReasonLength);
            revision.Property(row => row.DecisionReason).HasMaxLength(ListingRevision.ReasonLength);
            revision.Property(row => row.Attributes).HasAttributeConversion();
            // The database fills these, so that they cannot differ from the text.
            revision.Property<string>(SearchTitle).HasComputedColumnSql("catalogue.search_form(title)", stored: true);
            revision.Property<string?>(SearchNotes).HasComputedColumnSql("catalogue.search_form(notes)", stored: true);
            revision.HasIndex(row => new { row.BrandId, row.ProductId, row.Number }).IsUnique();
            revision.HasIndex(row => new { row.BrandId, row.ProductId }).IsUnique()
                .HasFilter("status IN ('published', 'review')");
            revision.HasIndex(row => new { row.SubmittedAt, row.Id }).HasFilter("status = 'review'");
        });

        modelBuilder.Entity<RevisionVariant>(variant =>
        {
            variant.ToTable("revision_variants");
            variant.HasKey(row => new { row.BrandId, row.ProductId, row.RevisionId, row.Id });
            variant.HasOne<ListingRevision>().WithMany(revision => revision.Variants)
                .HasForeignKey(row => new { row.BrandId, row.ProductId, row.RevisionId }).OnDelete(DeleteBehavior.Restrict);
            variant.HasOne<TaxonomyTerm>().WithMany().HasForeignKey(row => row.Format).OnDelete(DeleteBehavior.Restrict);
            variant.HasOne<TaxonomyTerm>().WithMany().HasForeignKey(row => row.Grind).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RevisionOffer>(offer =>
        {
            offer.ToTable("revision_offers", table =>
            {
                table.HasCheckConstraint("ck_revision_offers_positive", "satang > 0");
                table.HasCheckConstraint("ck_revision_offers_availability",
                    "availability IN ('available', 'coming_soon', 'sold_out', 'discontinued')");
            });
            offer.HasKey(row => new { row.BrandId, row.ProductId, row.RevisionId, row.VariantId });
            offer.HasOne<RevisionVariant>().WithOne(variant => variant.Offer)
                .HasForeignKey<RevisionOffer>(row => new { row.BrandId, row.ProductId, row.RevisionId, row.VariantId })
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RevisionTerm>(term =>
        {
            term.ToTable("revision_terms");
            term.HasKey(row => new { row.BrandId, row.ProductId, row.RevisionId, row.TermId });
            term.HasOne<ListingRevision>().WithMany(revision => revision.Terms)
                .HasForeignKey(row => new { row.BrandId, row.ProductId, row.RevisionId }).OnDelete(DeleteBehavior.Restrict);
            term.HasOne<TaxonomyTermRevision>().WithMany()
                .HasForeignKey(row => new { row.TermId, row.TermVersion }).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RevisionImage>(image =>
        {
            image.ToTable("revision_images");
            image.HasKey(row => new { row.BrandId, row.ProductId, row.RevisionId, row.ImageId });
            image.HasOne<ListingRevision>().WithMany(revision => revision.Images)
                .HasForeignKey(row => new { row.BrandId, row.ProductId, row.RevisionId }).OnDelete(DeleteBehavior.Restrict);
            image.HasOne<ProductImage>().WithMany()
                .HasForeignKey(row => new { row.BrandId, row.ProductId, row.ImageId }).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
