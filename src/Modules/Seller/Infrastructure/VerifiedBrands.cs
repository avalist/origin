using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Brands;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Infrastructure;

internal sealed class VerifiedBrands(SellerDbContext context, TimeProvider time) : IVerifiedBrands
{
    public async Task<VerifiedBrand?> FindAsync(Guid brandId, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var found = await (
            from approval in context.Approvals.AsNoTracking().Where(Approval.CountsAt(now))
            join submission in context.Submissions.AsNoTracking()
                on new { approval.BrandId, approval.SubmissionId } equals new { submission.BrandId, SubmissionId = submission.Id }
            where approval.BrandId == brandId
            select new { approval, submission }).SingleOrDefaultAsync(cancellationToken);
        if (found is null)
            return null;

        var channels = await context.VerifiedChannels(now).Where(row => row.Channel.BrandId == brandId)
            .OrderBy(row => row.Channel.CreatedAt).ThenBy(row => row.Channel.Id)
            .Select(row => new { row.Channel.Id, row.Channel.Type, row.Channel.Address, CheckedAt = row.Check.DecidedAt!.Value })
            .ToListAsync(cancellationToken);

        // A version cannot be submitted without the parts that are not checked for null here.
        var (row, valid) = (found.submission, found.approval);
        return new(
            new(row.PublicName!, row.LegalName!, row.Categories, row.Roles, row.District!, row.Province!,
                row.FullAddressIsPublic ? new(row.AddressLine!, row.Subdistrict!, row.PostalCode!) : null,
                row.PublicEmail, row.PublicPhone, valid.StartedAt,
                // A channel that was checked again before its verification ended is listed once.
                [.. channels.GroupBy(channel => channel.Id).Select(checks => checks.MaxBy(check => check.CheckedAt)!)
                    .Select(channel => new PublicBrandChannel(channel.Id, channel.Type, channel.Address, channel.CheckedAt))]),
            valid.ValidUntil);
    }
}
