using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Catalogue.Domain;

namespace Origin.Modules.Catalogue.Infrastructure;

internal sealed class CatalogueDbContext(DbContextOptions<CatalogueDbContext> options) : DbContext(options)
{
    internal const string Schema = "catalogue";
    internal const string UniqueTermCode = "ix_terms_category_field_code";

    public DbSet<TaxonomyTerm> Terms => Set<TaxonomyTerm>();

    public void RecordRevision(TaxonomyTerm term, string action, IActorContext actor, TimeProvider time)
    {
        Add(new TaxonomyTermRevision(term.Id, term.Version, term.Label, term.Retired));
        this.AppendAudit(new AuditEntry(action, new AuditActor("operator", actor.AccountId!.Value.ToString()),
            new AuditTarget("taxonomy_term", term.Id.ToString()), AuditOutcome.Success), time);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema).MapAuditAppend();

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

        modelBuilder.Entity<TaxonomyTermRevision>(revision =>
        {
            revision.ToTable("term_history");
            revision.HasKey(row => new { row.TermId, row.Version });
            revision.Property(row => row.Label).HasMaxLength(TaxonomySchema.LabelLength);
            revision.HasOne<TaxonomyTerm>().WithMany().HasForeignKey(row => row.TermId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
