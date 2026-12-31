using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.CheckInactivity;

internal static class InactivityStep
{
    public const string Warn = "warn";
    public const string Hide = "hide";
}

/// <summary>Asks later whether a brand is still without activity since a day. Delivered when the step is due.</summary>
/// <param name="AggregateId">The brand.</param>
/// <param name="ActiveOn">The last active day when this was raised.</param>
/// <param name="Step">One of <see cref="InactivityStep"/>.</param>
internal sealed record BrandInactivityCheck(Guid AggregateId, DateOnly ActiveOn, string Step) : IIntegrationEvent
{
    public static string EventType => "seller.brand_inactivity_check.v1";

    public int AggregateVersion => Step == InactivityStep.Hide ? 2 : 1;
}

/// <summary>
/// Only tells the owner. What is hidden follows from the date, whether or not this runs. A brand without a published
/// product at the warning hears nothing, also not later.
/// </summary>
internal sealed class BrandInactivityCheckHandler(
    SellerDbContext context, IPublishedProducts products, BrandInactivity inactivity, RecoverySettings recovery,
    TimeProvider time) : IEventHandler<BrandInactivityCheck>
{
    public async Task HandleAsync(
        BrandInactivityCheck integrationEvent, EventDelivery delivery, CancellationToken cancellationToken)
    {
        var (brandId, activeOn, step) = integrationEvent;
        if (!await context.Brands.AnyAsync(row => row.Id == brandId && row.LastActiveOn == activeOn, cancellationToken))
            return;

        if (step == InactivityStep.Warn)
        {
            if ((await products.ListAsync(brandId, 0, 1, cancellationToken)).Count == 0)
                return;
            context.AppendEvent(
                integrationEvent with { Step = InactivityStep.Hide }, recovery, time, inactivity.HidesAt(activeOn));
        }

        context.AppendEvent(new BrandInactive(brandId, integrationEvent.AggregateVersion), recovery, time);
    }
}
