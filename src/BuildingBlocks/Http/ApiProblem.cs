using System.Text.Json.Serialization;

namespace Origin.BuildingBlocks.Http;

/// <summary>
/// The RFC 9457 body of every API failure. <see cref="Code"/> is stable, so clients branch on it.
/// The path is never included as <c>instance</c>, because paths can carry identifiers.
/// </summary>
public sealed record ApiProblem(
    string Type,
    string Title,
    int Status,
    string Code,
    string TraceId,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Detail = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyDictionary<string, IReadOnlyList<FieldError>>? Errors = null)
{
    public const string ContentType = "application/problem+json";
}

/// <summary>One failed rule. The dictionary key holds its camelCase field path, or is empty for the whole request.</summary>
public sealed record FieldError(string Code, string Message);
