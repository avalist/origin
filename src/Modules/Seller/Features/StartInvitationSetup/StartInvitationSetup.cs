using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.Shared;

namespace Origin.Modules.Seller.Features.StartInvitationSetup;

internal sealed record StartInvitationSetupCommand(string Token) : ICommand<Result>
{
    // The generated text of a record would put the token into logs.
    public override string ToString() => nameof(StartInvitationSetupCommand);
}

internal sealed class StartInvitationSetupValidator : AbstractValidator<StartInvitationSetupCommand>
{
    public StartInvitationSetupValidator() => RuleFor(command => command.Token).InvitationToken();
}

/// <summary>
/// Holding the link proves access to the invited mailbox. Only an address that never finished setup can start from it,
/// which the Identity module checks while it starts the session.
/// </summary>
internal sealed class StartInvitationSetupCommandHandler(InvitationLinks links, IBrandAccounts accounts)
    : ICommandHandler<StartInvitationSetupCommand, Result>
{
    public async Task<Result> Handle(StartInvitationSetupCommand request, CancellationToken cancellationToken)
    {
        var found = await links.FindAsync(request.Token, cancellationToken);
        if (!found.TryGetValue(out var link))
            return found.Errors[0];

        return await accounts.StartSetupAsync(link.Invitation.Email, cancellationToken)
            ? Result.Success()
            : InvitationError.AccountUnavailable();
    }
}

internal sealed class StartInvitationSetupEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/brand/invitations/start-setup",
                async (StartInvitationSetupCommand command, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(command, cancellationToken)).ToHttpResult(() => TypedResults.NoContent()))
            .AllowAnonymous()
            .RequireRateLimiting(ApiSecurityExtensions.SecretCheckLimit)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status403Forbidden, StatusCodes.Status409Conflict,
                StatusCodes.Status429TooManyRequests)
            .WithName("StartInvitationSetup")
            .WithTags("Brand");
}
