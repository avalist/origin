using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.ListBrands;

internal sealed record ListBrandsQuery(string? Cursor, int? Limit) : IQuery<Result<BrandPage>>;

/// <summary>How many of all brands are in a category. A brand in two categories counts in both.</summary>
internal sealed record CategoryTotal(string Category, int Brands);

/// <summary>Newest first.</summary>
internal sealed record BrandPage(
    IReadOnlyList<BrandResponse> Items, string? NextCursor, IReadOnlyList<CategoryTotal> CategoryTotals);

internal sealed class ListBrandsValidator : AbstractValidator<ListBrandsQuery>
{
    public ListBrandsValidator()
    {
        RuleFor(query => query.Limit).InclusiveBetween(1, 100).WithMessage("Ask for 1 to 100 brands.");
        RuleFor(query => query.Cursor).Must(cursor => cursor is null || PageCursor.TryRead(cursor, out _))
            .WithErrorCode("cursor_invalid").WithMessage("The cursor is not valid.");
    }
}

internal sealed class ListBrandsQueryHandler(
    SellerDbContext context, BrandInactivity inactivity, TimeProvider time)
    : IQueryHandler<ListBrandsQuery, Result<BrandPage>>
{
    private const int DefaultLimit = 50;

    public async Task<Result<BrandPage>> Handle(ListBrandsQuery request, CancellationToken cancellationToken)
    {
        var limit = request.Limit ?? DefaultLimit;
        var brands = context.Brands.AsNoTracking();
        if (request.Cursor is { } value && PageCursor.TryRead(value, out var cursor))
        {
            brands = brands.Where(row => row.CreatedAt < cursor.OccurredAt
                || (row.CreatedAt == cursor.OccurredAt && row.Id.CompareTo(cursor.Id) < 0));
        }

        // One more than asked for shows whether another page exists.
        var found = await brands.OrderByDescending(row => row.CreatedAt).ThenByDescending(row => row.Id)
            .Take(limit + 1).ToListAsync(cancellationToken);
        var page = found.Take(limit).ToList();
        var next = found.Count > limit ? new PageCursor(page[^1].CreatedAt, page[^1].Id).Write() : null;

        var totals = await context.Brands.SelectMany(row => row.Categories).GroupBy(category => category)
            .Select(group => new { Category = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Category, group => group.Count, cancellationToken);

        return new BrandPage(
            await context.ToResponsesAsync(page, inactivity, time.GetUtcNow(), cancellationToken), next,
            [.. BrandCategories.All.Select(category => new CategoryTotal(category, totals.GetValueOrDefault(category)))]);
    }
}

internal sealed class ListBrandsEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet(BrandResponses.Path,
                async ([AsParameters] ListBrandsQuery query, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(query, cancellationToken)).ToHttpResult(page => TypedResults.Ok(page)))
            .RequirePermission(Permissions.BrandRead)
            .Produces<BrandPage>()
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden)
            .WithName("ListBrands")
            .WithTags("Admin");
}
