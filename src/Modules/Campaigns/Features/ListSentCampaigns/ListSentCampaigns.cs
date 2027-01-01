using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Campaigns.Domain;
using Origin.Modules.Campaigns.Infrastructure;

namespace Origin.Modules.Campaigns.Features.ListSentCampaigns;

/// <summary>
/// <c>Filter</c> is <c>submitted</c> for what an operator must decide, oldest sent first, or <c>approved</c>, newest sent
/// first. Without one it is <c>submitted</c>.
/// </summary>
internal sealed record ListSentCampaignsQuery(string? Filter, string? Cursor, int? Limit) : IQuery<Result<SentCampaignPage>>;

/// <summary>
/// <c>BrandName</c> is null while visitors cannot see the brand. <c>Phase</c> is <c>upcoming</c>, <c>running</c> or
/// <c>ended</c> if it is approved, and null otherwise.
/// </summary>
internal sealed record SentCampaignResponse(
    Guid Id, Guid BrandId, string? BrandName, string Type, string Status, string? Phase, DateOnly? FirstDay, int? Days,
    DateOnly? LastDay, DateTimeOffset SentAt);

internal sealed record SentCampaignPage(IReadOnlyList<SentCampaignResponse> Items, string? NextCursor);

internal sealed class ListSentCampaignsValidator : AbstractValidator<ListSentCampaignsQuery>
{
    public ListSentCampaignsValidator()
    {
        RuleFor(query => query.Filter)
            .Must(value => value is null or CampaignStatus.Submitted or CampaignStatus.Approved)
            .WithErrorCode("filter_invalid").WithMessage("Choose submitted or approved.");
        RuleFor(query => query.Limit).InclusiveBetween(1, 100)
            .WithErrorCode("limit_invalid").WithMessage("Ask for 1 to 100 campaigns.");
        RuleFor(query => query.Cursor).Must(cursor => cursor is null || PageCursor.TryRead(cursor, out _))
            .WithErrorCode("cursor_invalid").WithMessage("The cursor is not valid.");
    }
}

internal sealed class ListSentCampaignsHandler(CampaignsDbContext context, IDiscoverableBrands brands, TimeProvider time)
    : IQueryHandler<ListSentCampaignsQuery, Result<SentCampaignPage>>
{
    private const int DefaultLimit = 50;

    public async Task<Result<SentCampaignPage>> Handle(ListSentCampaignsQuery request, CancellationToken cancellationToken)
    {
        var limit = request.Limit ?? DefaultLimit;
        var status = request.Filter ?? CampaignStatus.Submitted;
        var campaigns = context.Campaigns.AsNoTracking().Where(row => row.Status == status);
        PageCursor? after = request.Cursor is { } value && PageCursor.TryRead(value, out var cursor) ? cursor : null;
        campaigns = status == CampaignStatus.Submitted ? OldestFirst(campaigns, after) : NewestFirst(campaigns, after);

        // One more than asked for shows whether another page exists.
        var found = await campaigns.Take(limit + 1).ToListAsync(cancellationToken);
        var page = found.Take(limit).ToList();
        var names = page.Count == 0 ? [] : (await brands.ListAsync(cancellationToken))
            .ToDictionary(brand => brand.Id, brand => brand.PublicName);
        var today = CampaignSettings.DayOf(time.GetUtcNow());
        return new SentCampaignPage(
            [
                .. page.Select(row => new SentCampaignResponse(row.Id, row.BrandId, names.GetValueOrDefault(row.BrandId),
                    row.Type, row.Status, row.PhaseOn(today), row.FirstDay, row.Days, row.LastDay, row.SentAt!.Value))
            ],
            found.Count > limit ? new PageCursor(page[^1].SentAt!.Value, page[^1].Id).Write() : null);
    }

    private static IQueryable<Campaign> OldestFirst(IQueryable<Campaign> campaigns, PageCursor? after)
    {
        if (after is { } cursor)
        {
            campaigns = campaigns.Where(row => row.SentAt > cursor.OccurredAt
                || (row.SentAt == cursor.OccurredAt && row.Id.CompareTo(cursor.Id) > 0));
        }
        return campaigns.OrderBy(row => row.SentAt).ThenBy(row => row.Id);
    }

    private static IQueryable<Campaign> NewestFirst(IQueryable<Campaign> campaigns, PageCursor? after)
    {
        if (after is { } cursor)
        {
            campaigns = campaigns.Where(row => row.SentAt < cursor.OccurredAt
                || (row.SentAt == cursor.OccurredAt && row.Id.CompareTo(cursor.Id) < 0));
        }
        return campaigns.OrderByDescending(row => row.SentAt).ThenByDescending(row => row.Id);
    }
}

internal static class ListSentCampaignsEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/campaigns",
                async ([AsParameters] ListSentCampaignsQuery query, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(query, cancellationToken)).ToHttpResult(TypedResults.Ok))
            .Produces<SentCampaignPage>()
            .ProducesProblems(StatusCodes.Status400BadRequest)
            .WithName("ListSentCampaigns")
            .WithTags("Admin");
}
