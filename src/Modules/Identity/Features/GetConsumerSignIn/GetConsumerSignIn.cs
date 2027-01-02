using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Identity.Features.Shared;
using Origin.Modules.Identity.Infrastructure;
using Origin.Modules.Identity.Infrastructure.Persistence;

namespace Origin.Modules.Identity.Features.GetConsumerSignIn;

/// <param name="CanOpenAccount">Whether new accounts can be opened now. Signing in to an existing one always works.</param>
/// <param name="EmailCodes">Whether codes by email are on.</param>
/// <param name="Providers">The providers that are set up, in the order in which people see them.</param>
/// <param name="Code">The code that this browser waits for, if there is one.</param>
/// <param name="PendingProvider">The provider with which this browser came back, until the person decides.</param>
internal sealed record ConsumerSignInResponse(
    bool CanOpenAccount, bool EmailCodes, IReadOnlyList<string> Providers, SentCodeResponse? Code,
    PendingProviderResponse? PendingProvider);

/// <param name="Email">Null unless the provider says that it checked the address.</param>
/// <param name="EmailHasAccount">Then no second account can be opened with this email. The person signs in to that one first, or opens one without an email.</param>
internal sealed record PendingProviderResponse(string Provider, string? Email, bool EmailHasAccount)
{
    // The generated text of a record would put the address into logs.
    public override string ToString() => nameof(PendingProviderResponse);
}

/// <param name="SentTo">What the visitor entered. It does not mean that an email was sent.</param>
/// <param name="Purpose"><c>sign_in</c>, or <c>change_email</c> for the account that is signed in.</param>
/// <param name="ExpiresAt">When the code stops working.</param>
internal sealed record SentCodeResponse(string SentTo, string Purpose, DateTimeOffset ExpiresAt)
{
    // The generated text of a record would put the address into logs.
    public override string ToString() => nameof(SentCodeResponse);
}

internal sealed record GetConsumerSignInQuery : IQuery<Result<ConsumerSignInResponse>>;

internal sealed class GetConsumerSignInQueryHandler(
    IdentityDbContext context, ConsumerProviders providers, PendingProviders pendings, ConsumerEmailCodes emailCodes,
    IActivityGate activities, IHttpContextAccessor accessor, TimeProvider time)
    : IQueryHandler<GetConsumerSignInQuery, Result<ConsumerSignInResponse>>
{
    public async Task<Result<ConsumerSignInResponse>> Handle(GetConsumerSignInQuery request, CancellationToken cancellationToken)
    {
        var allowed = await activities.CheckAsync(Activity.ConsumerAccounts, brandId: null, cancellationToken);
        var browser = emailCodes.Enabled ? ConsumerCookie.Code.ReadHash(accessor.HttpContext!.Request) : null;
        var code = browser is null
            ? null
            : await context.ConsumerCodes.AsNoTracking().SingleOrDefaultAsync(row => row.BrowserHash == browser, cancellationToken);
        // Whoever holds this cookie has proved the address at the provider, so they may learn that it has an account.
        var pending = pendings.Find();
        var emailHasAccount = pending?.Email is not null
            && await context.Consumers.AnyAsync(row => row.Email == pending.Email, cancellationToken);
        return new ConsumerSignInResponse(allowed.IsSuccess, emailCodes.Enabled, providers.Names,
            code?.IsUsable(time.GetUtcNow()) == true ? new SentCodeResponse(code.Email, code.Purpose, code.ExpiresAt) : null,
            pending is null ? null : new PendingProviderResponse(pending.Provider, pending.Email, emailHasAccount));
    }
}

internal sealed class GetConsumerSignInEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet($"{ConsumerEndpoints.Path}/sign-in", async (ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetConsumerSignInQuery(), cancellationToken))
                    .ToHttpResult(response => TypedResults.Ok(response)))
            .AllowAnonymous()
            .Produces<ConsumerSignInResponse>()
            .WithName("GetConsumerSignIn")
            .WithTags(ConsumerEndpoints.Tag);
}
