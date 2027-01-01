using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Catalogue.Features.Shared;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.ListNewReleases;

/// <summary>Products of all brands that were published for the first time in the last 90 days, newest first.</summary>
internal sealed record ListNewReleasesQuery(int Page) : IQuery<Result<NewReleasesResponse>>;

/// <param name="PageCount">0 if there is nothing. A page after the last one is empty.</param>
internal sealed record NewReleasesResponse(IReadOnlyList<DiscoveredProductCard> Items, int Total, int Page, int PageCount);

internal sealed class ListNewReleasesValidator : AbstractValidator<ListNewReleasesQuery>
{
    public ListNewReleasesValidator() => RuleFor(query => query.Page).ListPage();
}

internal sealed class ListNewReleasesHandler(DiscoverableProducts products, TimeProvider time)
    : IQueryHandler<ListNewReleasesQuery, Result<NewReleasesResponse>>
{
    private const int Days = 90;

    public async Task<Result<NewReleasesResponse>> Handle(ListNewReleasesQuery request, CancellationToken cancellationToken)
    {
        var since = time.GetUtcNow().AddDays(-Days);
        await using var snapshot = await products.ReadAsync(cancellationToken);
        var releases = snapshot.Products.Where(row => row.Product.FirstPublishedAt >= since);
        var total = await releases.CountAsync(cancellationToken);
        var items = await snapshot.FindCardsAsync(
            releases.OrderByDescending(row => row.Product.FirstPublishedAt).ThenBy(row => row.Product.Id)
                .Page(request.Page), cancellationToken);
        return new NewReleasesResponse(items, total, request.Page, ProductPages.CountOf(total));
    }
}

internal static class ListNewReleasesEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/public/new-releases",
                async (ISender sender, CancellationToken cancellationToken, int page = 1) =>
                    (await sender.Send(new ListNewReleasesQuery(page), cancellationToken)).ToHttpResult(TypedResults.Ok))
            .AllowAnonymous()
            .Produces<NewReleasesResponse>()
            .ProducesProblems(StatusCodes.Status400BadRequest)
            .WithName("ListNewReleases")
            .WithTags("Public");
}
