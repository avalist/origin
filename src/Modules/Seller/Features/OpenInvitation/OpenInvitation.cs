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
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.OpenInvitation;

/// <summary>The token is in the body, so that it stays out of addresses and their logs.</summary>
internal sealed record OpenInvitationQuery(string Token) : IQuery<Result<OpenedInvitationResponse>>
{
    // The generated text of a record would put the token into logs.
    public override string ToString() => nameof(OpenInvitationQuery);
}

/// <summary>
/// <c>Role</c> is <c>owner</c> or <c>staff</c>. <c>NextStep</c> is <c>set_up</c> (start setup from this link),
/// <c>sign_in</c> or <c>setup_code</c> (the account was reset, so it needs the code from that reset).
/// </summary>
internal sealed record OpenedInvitationResponse(
    string BrandName, string Role, string Email, DateTimeOffset ExpiresAt, string NextStep)
{
    public override string ToString() => nameof(OpenedInvitationResponse);
}

internal sealed class OpenInvitationValidator : AbstractValidator<OpenInvitationQuery>
{
    public OpenInvitationValidator() => RuleFor(query => query.Token).InvitationToken();
}

internal sealed class OpenInvitationQueryHandler(InvitationLinks links, SellerDbContext context)
    : IQueryHandler<OpenInvitationQuery, Result<OpenedInvitationResponse>>
{
    public async Task<Result<OpenedInvitationResponse>> Handle(
        OpenInvitationQuery request, CancellationToken cancellationToken)
    {
        var found = await links.FindAsync(request.Token, cancellationToken);
        if (!found.TryGetValue(out var link))
            return found.Errors[0];

        var (invitation, account) = link;
        var brandName = await context.Brands.Where(row => row.Id == invitation.BrandId)
            .Select(row => row.Name).SingleAsync(cancellationToken);
        var nextStep = account switch
        {
            BrandAccountState.New => "set_up",
            BrandAccountState.Reset => "setup_code",
            _ => "sign_in"
        };
        return new OpenedInvitationResponse(
            brandName, invitation.Role, invitation.Email, invitation.ExpiresAt, nextStep);
    }
}

internal sealed class OpenInvitationEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/brand/invitations/open",
                async (OpenInvitationQuery query, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(query, cancellationToken)).ToHttpResult(opened => TypedResults.Ok(opened)))
            .AllowAnonymous()
            .RequireRateLimiting(ApiSecurityExtensions.SecretCheckLimit)
            .Produces<OpenedInvitationResponse>()
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status403Forbidden, StatusCodes.Status409Conflict,
                StatusCodes.Status429TooManyRequests)
            .WithName("OpenInvitation")
            .WithTags("Brand");
}
