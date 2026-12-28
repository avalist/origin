using FluentValidation;
using Origin.Modules.Seller.Domain;

namespace Origin.Modules.Seller.Features.Shared;

internal interface IBrandDetails
{
    string Name { get; }
    IReadOnlyList<string> Categories { get; }
}

internal static class BrandValidation
{
    public static void CheckDetails<T>(this AbstractValidator<T> validator) where T : IBrandDetails
    {
        validator.RuleFor(request => request.Name)
            .Must(value => value?.Trim() is { Length: > 0 and <= BrandLimits.Name } name && !name.Any(char.IsControl))
            .WithErrorCode("name_invalid").WithMessage("Give a name of 1 to 120 characters on one line.");
        validator.RuleFor(request => request.Categories)
            .Must(values => values is { Count: > 0 }
                && values.All(value => BrandCategories.All.Contains(value, StringComparer.Ordinal))
                && values.Distinct(StringComparer.Ordinal).Count() == values.Count)
            .WithErrorCode("categories_invalid")
            .WithMessage("Choose at least one of: coffee, tea, matcha, craft_chocolate.");
    }
}
