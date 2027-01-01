using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Origin.Modules.Seller.Infrastructure;

/// <summary>A brand with the approval that counts and the version that it approved.</summary>
internal sealed record ApprovedBrand
{
    public required Approval Approval { get; init; }
    public required Submission Submission { get; init; }
}

internal static class ApprovedBrands
{
    /// <summary>
    /// The one condition for showing anything of a brand: it is approved, and no operator hides it. At most one row for
    /// each brand.
    /// </summary>
    public static IQueryable<ApprovedBrand> ApprovedAndShown(this SellerDbContext context) =>
        from approval in context.Approvals.AsNoTracking().Where(Approval.Counts)
        join submission in context.Submissions.AsNoTracking()
            on new { approval.BrandId, approval.SubmissionId } equals new { submission.BrandId, SubmissionId = submission.Id }
        where !context.EnforcementActions.Where(EnforcementAction.IsActive)
            .Any(row => row.BrandId == approval.BrandId && row.Target == EnforcementTarget.Brand)
        select new ApprovedBrand { Approval = approval, Submission = submission };
}
