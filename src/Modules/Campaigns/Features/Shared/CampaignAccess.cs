using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Campaigns.Domain;
using Origin.Modules.Campaigns.Infrastructure;

namespace Origin.Modules.Campaigns.Features.Shared;

internal static class CampaignAudit
{
    private const int LongestReason = 300;

    /// <summary>Never records the content. A reason that is too long for the record is cut, and the decision keeps all of it.</summary>
    public static void AuditCampaign(this CampaignsDbContext context, string action, AuditActor actor, Campaign campaign,
        string statusBefore, TimeProvider time, string? reason = null) =>
        context.AppendAudit(new AuditEntry(action, actor, new AuditTarget("campaign", campaign.Id.ToString()), AuditOutcome.Success)
        {
            Scope = new AuditTarget("brand", campaign.BrandId.ToString()),
            Reason = Shorten(reason),
            Changes = new AuditChanges("status").Add("status", statusBefore, campaign.Status)
        }, time);

    private static string? Shorten(string? reason)
    {
        if (reason is null || reason.Length <= LongestReason)
            return reason;
        // Half of a character that takes two places could not be stored.
        var length = char.IsHighSurrogate(reason[LongestReason - 2]) ? LongestReason - 2 : LongestReason - 1;
        return reason[..length] + "…";
    }
}

/// <summary>What the requests of an owner share. The endpoint checks that the caller is the owner.</summary>
internal sealed class CampaignAccess(IBrandContext caller, IActorContext actor, IActivityGate gate,
    CampaignsDbContext context, TimeProvider time)
{
    public Guid BrandId => caller.BrandId;

    /// <summary>
    /// For saving and sending, which stop while campaigns are off. Everything else must work then, so that a pause never
    /// traps a brand.
    /// </summary>
    public Task<Result> CheckOpenAsync(CancellationToken cancellationToken) =>
        gate.CheckAsync(Activity.Campaigns, BrandId, cancellationToken);

    /// <summary>For telling the owner, which is no attempt to do anything.</summary>
    public async Task<bool> IsOpenAsync(CancellationToken cancellationToken) =>
        (await gate.FindAllowedAsync(Activity.Campaigns, [BrandId], cancellationToken)).Contains(BrandId);

    /// <summary>Never records the content.</summary>
    public void Audit(string action, Campaign campaign, string statusBefore) =>
        context.AuditCampaign(action, new AuditActor("brand_user", actor.AccountId!.Value.ToString()), campaign, statusBefore, time);
}
