using Origin.Modules.Catalogue.Domain;

namespace Origin.Modules.Catalogue.Features.Shared;

internal sealed record TaxonomyTermResponse(
    Guid Id, string Category, string Field, string Code, string Label, bool RequiresGrind, bool Retired, int Version)
{
    public static TaxonomyTermResponse From(TaxonomyTerm term) =>
        new(term.Id, term.Category, term.Field, term.Code, term.Label, term.RequiresGrind, term.Retired, term.Version);
}
