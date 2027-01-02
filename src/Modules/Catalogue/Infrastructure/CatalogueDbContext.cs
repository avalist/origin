using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Catalogue.Domain;

namespace Origin.Modules.Catalogue.Infrastructure;

internal sealed class CatalogueDbContext(DbContextOptions<CatalogueDbContext> options) : DbContext(options)
{
    internal const string Schema = "catalogue";
    internal const string UniqueTermCode = "ix_terms_category_field_code";

    public DbSet<ProductImage> Images => Set<ProductImage>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductDraft> Drafts => Set<ProductDraft>();

    public DbSet<ListingRevision> ListingRevisions => Set<ListingRevision>();

    public DbSet<Restock> Restocks => Set<Restock>();

    public DbSet<TaxonomyTerm> Terms => Set<TaxonomyTerm>();

    /// <summary>One revision can hold more than one change, such as a new label and the retirement. Each is audited.</summary>
    public void RecordRevision(TaxonomyTerm term, IActorContext actor, TimeProvider time, params IEnumerable<string> actions)
    {
        Add(new TaxonomyTermRevision(term.Id, term.Version, term.Label, term.Retired));
        foreach (var action in actions)
        {
            this.AppendAudit(new AuditEntry(action, new AuditActor("operator", actor.AccountId!.Value.ToString()),
                new AuditTarget("taxonomy_term", term.Id.ToString()), AuditOutcome.Success), time);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema).MapOutbox().MapHandlerReceipts();
        modelBuilder.MapListings();

        modelBuilder.Entity<ProductImage>(image =>
        {
            image.ToTable("images");
            image.HasKey(row => new { row.BrandId, row.ProductId, row.Id });
            image.HasIndex(row => row.Id).IsUnique();
            image.HasOne<ProductDraft>().WithMany(draft => draft.Images)
                .HasForeignKey(row => new { row.BrandId, row.ProductId });
            image.Property(row => row.State).HasConversion<string>().IsConcurrencyToken();
        });

        modelBuilder.Entity<Product>(product =>
        {
            product.ToTable("products");
            product.HasKey(row => new { row.BrandId, row.Id });
            product.Property(row => row.Category).HasMaxLength(TaxonomySchema.CodeLength);
        });

        modelBuilder.Entity<Restock>(restock =>
        {
            restock.ToTable("restocks");
            restock.Property(row => row.Id).ValueGeneratedNever();
            restock.HasOne<Product>().WithMany().HasForeignKey(row => new { row.BrandId, row.ProductId })
                .OnDelete(DeleteBehavior.Restrict);
            restock.HasIndex(row => new { row.BrandId, row.OccurredAt, row.Id });
        });

        modelBuilder.Entity<ProductDraft>(draft =>
        {
            draft.ToTable("drafts");
            draft.HasKey(row => new { row.BrandId, row.ProductId });
            draft.HasOne<Product>().WithOne().HasForeignKey<ProductDraft>(row => new { row.BrandId, row.ProductId });
            draft.Property(row => row.Version).IsConcurrencyToken();
            draft.Property(row => row.Title).HasMaxLength(ProductDraft.TitleLength);
            draft.Property(row => row.Description).HasMaxLength(ProductDraft.DescriptionLength);
            draft.Property(row => row.Claims).HasMaxLength(ProductDraft.ClaimsLength);
            draft.Property(row => row.Notes).HasMaxLength(ProductDraft.NotesLength);
            draft.Property(row => row.Attributes).HasAttributeConversion();
            draft.HasIndex(row => new { row.BrandId, row.UpdatedAt, row.ProductId }).IsDescending(false, true, false);
        });

        modelBuilder.Entity<DraftTaste>(link =>
        {
            link.ToTable("draft_tastes");
            link.HasKey(row => new { row.BrandId, row.ProductId, row.TermId });
            link.HasOne<ProductDraft>().WithMany(draft => draft.Tastes)
                .HasForeignKey(row => new { row.BrandId, row.ProductId });
            link.HasOne<TaxonomyTerm>().WithMany().HasForeignKey(row => row.TermId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DraftTag>(link =>
        {
            link.ToTable("draft_tags");
            link.HasKey(row => new { row.BrandId, row.ProductId, row.TermId });
            link.HasOne<ProductDraft>().WithMany(draft => draft.Tags)
                .HasForeignKey(row => new { row.BrandId, row.ProductId });
            link.HasOne<TaxonomyTerm>().WithMany().HasForeignKey(row => row.TermId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ProductVariant>(variant =>
        {
            variant.ToTable("variants", table =>
            {
                table.HasCheckConstraint("ck_variants_positive", "grams > 0 AND satang > 0");
                table.HasCheckConstraint("ck_variants_availability",
                    "availability IN ('available', 'coming_soon', 'sold_out', 'discontinued')");
            });
            variant.HasKey(row => new { row.BrandId, row.ProductId, row.Id });
            variant.HasOne<ProductDraft>().WithMany(draft => draft.Variants)
                .HasForeignKey(row => new { row.BrandId, row.ProductId });
            variant.HasOne<TaxonomyTerm>().WithMany().HasForeignKey(row => row.Format).OnDelete(DeleteBehavior.Restrict);
            variant.HasOne<TaxonomyTerm>().WithMany().HasForeignKey(row => row.Grind).OnDelete(DeleteBehavior.Restrict);
            variant.HasIndex(row => new { row.BrandId, row.ProductId, row.Grams, row.Format, row.Grind })
                .IsUnique().AreNullsDistinct(false);
        });

        modelBuilder.Entity<TaxonomyTerm>(term =>
        {
            term.ToTable("terms", table => table.HasCheckConstraint("ck_terms_grind",
                "requires_grind = (category = 'coffee' AND field = 'format' AND code = 'ground')"));
            term.Property(row => row.Id).ValueGeneratedNever();
            term.Property(row => row.Category).HasMaxLength(TaxonomySchema.CodeLength);
            term.Property(row => row.Field).HasMaxLength(TaxonomySchema.CodeLength);
            term.Property(row => row.Code).HasMaxLength(TaxonomySchema.CodeLength);
            term.Property(row => row.Label).HasMaxLength(TaxonomySchema.LabelLength);
            term.Property(row => row.RequiresGrind);
            term.Property(row => row.Version).IsConcurrencyToken();
            term.HasIndex(row => new { row.Category, row.Field, row.Code }).IsUnique().HasDatabaseName(UniqueTermCode);
        });

        modelBuilder.Entity<SearchWord>(word =>
        {
            word.ToTable("search_words");
            word.HasKey(row => new { row.Category, row.Field, row.Code, row.Word });
            word.Property(row => row.Category).HasMaxLength(TaxonomySchema.CodeLength);
            word.Property(row => row.Field).HasMaxLength(TaxonomySchema.CodeLength);
            word.Property(row => row.Code).HasMaxLength(TaxonomySchema.CodeLength);
            word.Property(row => row.Word).HasMaxLength(TaxonomySchema.LabelLength);
        });

        modelBuilder.Entity<TaxonomyTermRevision>(revision =>
        {
            revision.ToTable("term_history");
            revision.HasKey(row => new { row.TermId, row.Version });
            revision.Property(row => row.Label).HasMaxLength(TaxonomySchema.LabelLength);
            revision.HasOne<TaxonomyTerm>().WithMany().HasForeignKey(row => row.TermId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}

internal static class AttributeMapping
{
    /// <summary>Stores the attributes with the version of their shape, and refuses a version that it does not know.</summary>
    public static PropertyBuilder<AttributeDocument> HasAttributeConversion(this PropertyBuilder<AttributeDocument> property) =>
        property.HasColumnType("jsonb").HasConversion(
            document => JsonSerializer.Serialize(document, JsonSerializerOptions.Default), json => Read(json));

    private static AttributeDocument Read(string json) =>
        JsonSerializer.Deserialize<AttributeDocument>(json) is { Version: 1 } document
            ? document : throw new JsonException("Unknown attribute version.");
}
