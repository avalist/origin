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
/// <param name="Code">The code that this browser waits for, if there is one.</param>
internal sealed record ConsumerSignInResponse(bool CanOpenAccount, SentCodeResponse? Code);

/// <param name="SentTo">What the visitor entered. It does not mean that an email was sent.</param>
/// <param name="ExpiresAt">When the code stops working.</param>
internal sealed record SentCodeResponse(string SentTo, DateTimeOffset ExpiresAt)
{
    // The generated text of a record would put the address into logs.
    public override string ToString() => nameof(SentCodeResponse);
}

internal sealed record GetConsumerSignInQuery : IQuery<Result<ConsumerSignInResponse>>;

internal sealed class GetConsumerSignInQueryHandler(
    IdentityDbContext context, IActivityGate activities, IHttpContextAccessor accessor, TimeProvider time)
    : IQueryHandler<GetConsumerSignInQuery, Result<ConsumerSignInResponse>>
{
    public async Task<Result<ConsumerSignInResponse>> Handle(GetConsumerSignInQuery request, CancellationToken cancellationToken)
    {
        var allowed = await activities.CheckAsync(Activity.ConsumerAccounts, brandId: null, cancellationToken);
        var browser = ConsumerCookie.Code.ReadHash(accessor.HttpContext!.Request);
        var code = browser is null
            ? null
            : await context.ConsumerCodes.AsNoTracking().SingleOrDefaultAsync(row => row.BrowserHash == browser, cancellationToken);
        return new ConsumerSignInResponse(allowed.IsSuccess,
            code?.IsUsable(time.GetUtcNow()) == true ? new SentCodeResponse(code.Email, code.ExpiresAt) : null);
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
