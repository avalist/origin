namespace Origin.Modules.Catalogue.Domain;

internal sealed class TaxonomyTerm(Guid id, string category, string field, string code, string label, bool requiresGrind = false)
{
    public Guid Id { get; } = id;
    public string Category { get; } = category;
    public string Field { get; } = field;
    public string Code { get; } = code;
    public bool RequiresGrind { get; } = requiresGrind;
    public string Label { get; private set; } = label;
    public bool Retired { get; private set; }
    public int Version { get; private set; } = 1;

    public void Revise(string newLabel, bool retired)
    {
        Label = newLabel;
        Retired = retired;
        Version++;
    }
}

internal sealed record TaxonomyTermRevision(Guid TermId, int Version, string Label, bool Retired);
