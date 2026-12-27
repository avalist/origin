using System.Text.Json;

namespace Origin.BuildingBlocks.Auditing;

/// <summary>
/// Before and after values of a change. The caller lists the fields that are safe to store, and any other field
/// is refused, so a whole entity cannot end up in the audit trail.
/// </summary>
public sealed class AuditChanges(params string[] allowedFields)
{
    private readonly SortedDictionary<string, Change> _changes = new(StringComparer.Ordinal);

    public AuditChanges Add(string field, string? from, string? to)
    {
        if (!allowedFields.Contains(field, StringComparer.Ordinal))
            throw new ArgumentException($"Field '{field}' is not allowed in audit changes.", nameof(field));

        _changes[field] = new Change(from, to);
        return this;
    }

    internal string ToJson() => JsonSerializer.Serialize(_changes, JsonSerializerOptions.Web);

    private sealed record Change(string? From, string? To);
}