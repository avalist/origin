using FluentValidation;
using Origin.BuildingBlocks.Security;

namespace Origin.Modules.Engagement.Features.Shared;

internal static class SavedEndpoints
{
    public const string Path = "/consumer";

    public const string Tag = "Consumer";

    /// <summary>For an endpoint with <c>RequireConsumer</c>, which has already found the session.</summary>
    public static async Task<Guid> GetIdAsync(this IConsumerContext consumers, CancellationToken cancellationToken) =>
        await consumers.FindIdAsync(cancellationToken)
            ?? throw new InvalidOperationException("The endpoint does not require a consumer.");
}

/// <summary>Numbered pages of a consumer's own list.</summary>
internal static class SavedPages
{
    private const int Last = 500;

    public static int CountOf(int total, int size) => (total + size - 1) / size;

    public static IQueryable<T> Page<T>(this IOrderedQueryable<T> ordered, int page, int size) =>
        ordered.Skip((page - 1) * size).Take(size);

    public static void SavedPage<T>(this IRuleBuilder<T, int> rule) =>
        rule.InclusiveBetween(1, Last).WithErrorCode("page_invalid").WithMessage($"Ask for page 1 to {Last}.");
}
