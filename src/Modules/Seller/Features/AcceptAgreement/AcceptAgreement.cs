using System.Globalization;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.AcceptAgreement;

/// <summary><c>Version</c> and <c>Fingerprint</c> are those of the text that the owner was shown.</summary>
internal sealed record AcceptAgreementCommand(int Version, string Fingerprint) : ICommand<Result>;

internal sealed class AcceptAgreementValidator : AbstractValidator<AcceptAgreementCommand>
{
    public AcceptAgreementValidator()
    {
        RuleFor(command => command.Version).GreaterThan(0)
            .WithErrorCode("version_required").WithMessage("Give the version that was shown.");
        RuleFor(command => command.Fingerprint).NotEmpty()
            .WithErrorCode("fingerprint_required").WithMessage("Give the fingerprint of the version that was shown.");
    }
}

internal sealed class AcceptAgreementCommandHandler(
    SellerDbContext context, AgreementVersions versions, IActivityGate activities, IBrandContext caller,
    IActorContext actor, IHostEnvironment environment, TimeProvider time)
    : ICommandHandler<AcceptAgreementCommand, Result>
{
    public async Task<Result> Handle(AcceptAgreementCommand request, CancellationToken cancellationToken)
    {
        var current = versions.Current;
        if (current.IsPlaceholder && !environment.IsDevelopment())
            return AgreementError.Placeholder();
        if (request.Version != current.Number || request.Fingerprint != current.Fingerprint)
            return AgreementError.Changed();

        var allowed = await activities.CheckAsync(Activity.BrandOnboarding, caller.BrandId, cancellationToken);
        if (allowed.IsFailure)
            return allowed.Errors[0];

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (!await context.LockTeamAsync(caller, cancellationToken))
            return TeamError.NoLongerOwner();

        var accountId = actor.AccountId!.Value;
        // Accepting again, such as by a second click, keeps the first record.
        if (await context.AgreementAcceptances.AnyAsync(
                row => row.BrandId == caller.BrandId && row.AgreementVersion == current.Number && row.AccountId == accountId,
                cancellationToken))
            return Result.Success();

        context.Add(AgreementAcceptance.Of(current, caller.BrandId, accountId, time.GetUtcNow()));
        context.AppendAudit(
            new AuditEntry(AuditActions.AgreementAccepted, new AuditActor("brand_user", accountId.ToString()),
                new AuditTarget("agreement", current.Number.ToString(CultureInfo.InvariantCulture)), AuditOutcome.Success)
            {
                Scope = new AuditTarget("brand", caller.BrandId.ToString())
            },
            time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class AcceptAgreementEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/brand/agreement/accept",
                async (AcceptAgreementCommand command, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(command, cancellationToken)).ToHttpResult(() => TypedResults.NoContent()))
            .RequireBrandOwner()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden,
                StatusCodes.Status409Conflict)
            .WithName("AcceptAgreement")
            .WithTags("Brand");
}
