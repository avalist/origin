using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.ChangeStaffRights;

/// <summary><c>Rights</c> is the complete new list. <c>Version</c> is the one the owner saw.</summary>
internal sealed record ChangeStaffRightsCommand(IReadOnlyList<string> Rights, int Version) : ICommand<Result>
{
    [JsonIgnore]
    public Guid MembershipId { get; init; }
}

internal sealed class ChangeStaffRightsValidator : AbstractValidator<ChangeStaffRightsCommand>
{
    public ChangeStaffRightsValidator() => RuleFor(command => command.Rights).StaffRights();
}

internal sealed class ChangeStaffRightsCommandHandler(
    SellerDbContext context, IBrandContext caller, IActorContext actor, TimeProvider time)
    : ICommandHandler<ChangeStaffRightsCommand, Result>
{
    public async Task<Result> Handle(ChangeStaffRightsCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (!await context.LockTeamAsync(caller, cancellationToken))
            return TeamError.NoLongerOwner();

        var member = await context.FindMemberAsync(caller.BrandId, request.MembershipId, cancellationToken);
        if (member is null)
            return TeamError.MemberUnknown();
        if (member.Role == BrandRoles.Owner)
            return TeamError.OwnerFixed();
        if (member.Version != request.Version)
            return TeamError.MemberChanged();

        var current = await context.MembershipRights
            .Where(row => row.BrandId == caller.BrandId && row.MembershipId == member.Id)
            .ToListAsync(cancellationToken);
        var before = current.Select(row => row.Right).ToList().Ordered();
        var after = request.Rights.Ordered();
        context.RemoveRange(current.Where(row => !after.Contains(row.Right)));
        context.AddRange(after.Except(before).Select(right => new MembershipRight
        {
            BrandId = caller.BrandId,
            MembershipId = member.Id,
            Right = right
        }));
        member.RightsChanged();
        context.AuditMember(
            AuditActions.MembershipRightsChanged, member, actor.AccountId!.Value, time,
            new AuditChanges("rights").Add("rights", string.Join(',', before), string.Join(',', after)));
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class ChangeStaffRightsEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPut($"{TeamChanges.Path}/members/{{id:guid}}/rights",
                async (Guid id, ChangeStaffRightsCommand command, ISender sender,
                        CancellationToken cancellationToken) =>
                    (await sender.Send(command with { MembershipId = id }, cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .RequireBrandOwner()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden,
                StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("ChangeStaffRights")
            .WithTags("Brand");
}
