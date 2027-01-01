using System.Globalization;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Catalogue.Domain;
using Origin.Modules.Catalogue.Features.Shared;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.DiscoverProducts;

internal static class ProductSort
{
    public const string Newest = "newest";

    /// <summary>The lowest first.</summary>
    public const string Price = "price";
}

/// <summary>
/// Products of all brands. Filters take codes, brands take the address of the shop, and prices are whole baht. Values of
/// one filter widen the result, and different filters narrow it. What visitors search for is never stored or logged.
/// </summary>
internal sealed record DiscoverProductsQuery(
    [FromQuery(Name = "q")] string? Q = null,
    [FromQuery(Name = "category")] string? Category = null,
    [FromQuery(Name = "taste")] string[]? Taste = null,
    [FromQuery(Name = "tag")] string[]? Tag = null,
    [FromQuery(Name = "brand")] string[]? Brand = null,
    [FromQuery(Name = "origin")] string[]? Origin = null,
    [FromQuery(Name = "process")] string[]? Process = null,
    [FromQuery(Name = "roast")] string[]? Roast = null,
    [FromQuery(Name = "type")] string[]? Type = null,
    [FromQuery(Name = "processing")] string[]? Processing = null,
    [FromQuery(Name = "intendedUse")] string[]? IntendedUse = null,
    [FromQuery(Name = "cacaoOrigin")] string[]? CacaoOrigin = null,
    [FromQuery(Name = "format")] string[]? Format = null,
    [FromQuery(Name = "minPrice")] string? MinPrice = null,
    [FromQuery(Name = "maxPrice")] string? MaxPrice = null,
    [FromQuery(Name = "available")] bool? Available = null,
    [FromQuery(Name = "sort")] string? Sort = null,
    [FromQuery(Name = "page")] int Page = 1)
    : IQuery<Result<DiscoveredProductsResponse>>
{
    public const int HighestPrice = 1_000_000;

    /// <summary>Null unless the text is a whole number of baht within the limit.</summary>
    public static int? ToBaht(string? text) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var baht) && baht <= HighestPrice ? baht : null;
}

/// <param name="PageCount">0 if there is nothing. A page after the last one is empty.</param>
/// <param name="Filters">Those that can be used now. Without a category, those of the categories are absent.</param>
internal sealed record DiscoveredProductsResponse(IReadOnlyList<DiscoveredProductCard> Items, int Total, int Page,
    int PageCount, IReadOnlyList<ProductFilter> Filters);

/// <param name="Field">The name of the parameter, such as <c>intendedUse</c>.</param>
internal sealed record ProductFilter(string Field, IReadOnlyList<ProductFilterOption> Options);

/// <param name="Label">The current one. The value itself if nobody knows it.</param>
/// <param name="Count">How many products it would give with the other filters as they are.</param>
internal sealed record ProductFilterOption(string Value, string Label, int Count, bool Chosen);

internal sealed class DiscoverProductsValidator : AbstractValidator<DiscoverProductsQuery>
{
    private const int Values = 20;
    private const string Invalid = ProductSearch.Invalid;

    public DiscoverProductsValidator()
    {
        RuleFor(query => query.Q).Must(IsSearch).WithErrorCode(Invalid)
            .WithMessage(ProductSearch.TooLong);
        RuleFor(query => query.Taste).Must(Fits).WithErrorCode(Invalid).WithMessage(TooMany);
        RuleFor(query => query.Tag).Must(Fits).WithErrorCode(Invalid).WithMessage(TooMany);
        RuleFor(query => query.Brand).Must(Fits).WithErrorCode(Invalid).WithMessage(TooMany);
        RuleFor(query => query.Origin).Must(Fits).WithErrorCode(Invalid).WithMessage(TooMany);
        RuleFor(query => query.Process).Must(Fits).WithErrorCode(Invalid).WithMessage(TooMany);
        RuleFor(query => query.Roast).Must(Fits).WithErrorCode(Invalid).WithMessage(TooMany);
        RuleFor(query => query.Type).Must(Fits).WithErrorCode(Invalid).WithMessage(TooMany);
        RuleFor(query => query.Processing).Must(Fits).WithErrorCode(Invalid).WithMessage(TooMany);
        RuleFor(query => query.IntendedUse).Must(Fits).WithErrorCode(Invalid).WithMessage(TooMany);
        RuleFor(query => query.CacaoOrigin).Must(Fits).WithErrorCode(Invalid).WithMessage(TooMany);
        RuleFor(query => query.Format).Must(Fits).WithErrorCode(Invalid).WithMessage(TooMany);
        RuleFor(query => query.MinPrice).Must(IsPrice).WithErrorCode(Invalid).WithMessage(NotAPrice);
        RuleFor(query => query.MaxPrice).Must(IsPrice).WithErrorCode(Invalid).WithMessage(NotAPrice);
        RuleFor(query => query.MinPrice)
            .Must((query, _) => !(DiscoverProductsQuery.ToBaht(query.MinPrice) > DiscoverProductsQuery.ToBaht(query.MaxPrice)))
            .WithErrorCode(Invalid).WithMessage("The lowest price cannot be above the highest.");
        RuleFor(query => query.Sort).Must(sort => string.IsNullOrEmpty(sort) || sort is ProductSort.Newest or ProductSort.Price)
            .WithErrorCode(Invalid).WithMessage("Choose newest or price, or leave it out.");
        RuleFor(query => query.Page).ListPage();
    }

    private static string TooMany => $"Choose at most {Values} values.";
    private static string NotAPrice => $"Use whole baht from 0 to {DiscoverProductsQuery.HighestPrice}.";

    private static bool Fits(string[]? values) => values is not { Length: > Values };

    /// <summary>A form without JavaScript also sends the fields that were left empty.</summary>
    private static bool IsPrice(string? text) => string.IsNullOrEmpty(text) || DiscoverProductsQuery.ToBaht(text) is not null;

    private static bool IsSearch(string? text)
    {
        if (text is null)
            return true;
        if (text.Trim().Length > SearchText.Length || !ProductDraft.IsText(text))
            return false;
        // Punctuation separates words too, as in the normalized form.
        var words = string.Concat(text.Select(c => char.IsPunctuation(c) || char.IsSymbol(c) ? ' ' : c))
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return words.Length <= SearchText.Words;
    }
}

internal sealed class DiscoverProductsHandler(CatalogueDbContext context, DiscoverableProducts products)
    : IQueryHandler<DiscoverProductsQuery, Result<DiscoveredProductsResponse>>
{
    public async Task<Result<DiscoveredProductsResponse>> Handle(
        DiscoverProductsQuery request, CancellationToken cancellationToken)
    {
        await using var snapshot = await products.ReadAsync(cancellationToken);
        var read = await ProductSearch.ReadAsync(context, snapshot, request.Q, cancellationToken);
        if (!read.TryGetValue(out var search))
            return Result<DiscoveredProductsResponse>.Failure(read.Errors);
        var selection = await ProductSelection.ReadAsync(context, snapshot, search, request, cancellationToken);

        var found = await selection.FindAsync(cancellationToken);
        var ordered = request.Sort switch
        {
            ProductSort.Newest => ProductOrder.Newest(found),
            ProductSort.Price => ProductOrder.Price(found),
            _ when search is not null => ProductOrder.BestMatch(
                found, await search.RankAsync(selection.Chosen, found, cancellationToken)),
            _ => ProductOrder.Turns(found, selection.ChosenTastes)
        };
        var items = await snapshot.FindCardsAsync(
            [.. ordered.Skip((request.Page - 1) * ProductPages.Size).Take(ProductPages.Size)
                .Select(row => (row.Id, row.FirstPublishedAt))], cancellationToken);
        return new DiscoveredProductsResponse(items, found.Count, request.Page, ProductPages.CountOf(found.Count),
            await selection.ListFiltersAsync(found, cancellationToken));
    }
}

internal static class DiscoverProductsEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/public/products",
                async ([AsParameters] DiscoverProductsQuery query, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(query, cancellationToken)).ToHttpResult(TypedResults.Ok))
            .AllowAnonymous()
            .Produces<DiscoveredProductsResponse>()
            .ProducesProblems(StatusCodes.Status400BadRequest)
            .WithName("DiscoverProducts")
            .WithTags("Public");
}
