using Microsoft.EntityFrameworkCore;
using Origin.Modules.Catalogue.Domain;

namespace Origin.Modules.Catalogue.Infrastructure;

internal static class ListingMapping
{
    /// <summary>Submitted versions and their approvals. The migration also takes away the right to change content.</summary>
    public static void MapListings(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ListingRevision>(revision =>
        {
            revision.ToTable("listing_revisions", table => table.HasCheckConstraint("ck_listing_revisions_status",
                "status IN ('submitted', 'recalled', 'correction_required', 'rejected', 'approved')"));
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
            revision.Property(row => row.DecisionReason).HasMaxLength(ListingRevision.ReasonLength);
            revision.Property(row => row.Attributes).HasAttributeConversion();
            revision.HasIndex(row => new { row.BrandId, row.ProductId, row.Number }).IsUnique();
            revision.HasIndex(row => new { row.BrandId, row.ProductId }).IsUnique().HasFilter("status = 'submitted'");
            revision.HasIndex(row => new { row.SubmittedAt, row.Id }).HasFilter("status = 'submitted'");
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

        modelBuilder.Entity<ListingApproval>(approval =>
        {
            approval.ToTable("listing_approvals");
            approval.HasKey(row => new { row.BrandId, row.ProductId, row.RevisionId });
            approval.HasOne<ListingRevision>().WithOne(revision => revision.Approval)
                .HasForeignKey<ListingApproval>(row => new { row.BrandId, row.ProductId, row.RevisionId })
                .OnDelete(DeleteBehavior.Restrict);
            approval.Property(row => row.EndReason).HasMaxLength(ListingRevision.ReasonLength);
        });
    }
}
