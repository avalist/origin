using FluentValidation;

namespace Origin.Modules.Catalogue.Features.Shared;

/// <summary>Numbered pages of a public product list.</summary>
internal static class ProductPages
{
    public const int Size = 24;
    public const int Last = 500;

    public static int CountOf(int total) => (total + Size - 1) / Size;

    /// <summary>The query must have a complete order.</summary>
    public static IQueryable<T> Page<T>(this IQueryable<T> ordered, int page) => ordered.Skip((page - 1) * Size).Take(Size);

    public static void ListPage<T>(this IRuleBuilder<T, int> rule) =>
        rule.InclusiveBetween(1, Last).WithErrorCode("search_invalid").WithMessage($"Ask for page 1 to {Last}.");
}
