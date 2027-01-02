using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Identity.Domain;
using Origin.Modules.Identity.Features.Shared;
using Origin.Modules.Identity.Infrastructure;

namespace Origin.Modules.Identity.Features.ReturnFromProvider;

/// <summary>
/// What happens on <c>GET /consumer/providers/{provider}/callback</c>, after the handler of the provider has checked the
/// answer. The handler serves that path, so it is no endpoint. Every outcome leads to a page of the storefront.
/// </summary>
internal static partial class ProviderEvents
{
    public static void Set(RemoteAuthenticationEvents events)
    {
        events.OnTicketReceived = ReturnAsync;
        events.OnAccessDenied = context =>
        {
            context.Response.Redirect(StorefrontPages.ProviderCancelled);
            context.HandleResponse();
            return Task.CompletedTask;
        };
        events.OnRemoteFailure = context =>
        {
            Fail(context.HttpContext, context.Scheme, context.Failure);
            context.HandleResponse();
            return Task.CompletedTask;
        };
    }

    /// <summary>Counts the failure and leads back to sign-in. The reason is not logged, because it can repeat the answer.</summary>
    public static void Fail(HttpContext context, AuthenticationScheme scheme, Exception? reason)
    {
        var services = context.RequestServices;
        services.GetRequiredService<SecurityMetrics>().Consumer(ConsumerStep.ProviderFailed);
        LogFailure(services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(ProviderEvents)),
            ConsumerProviders.NameOf(scheme.Name), reason?.GetType().Name);
        context.Response.Redirect(StorefrontPages.ProviderFailed);
    }

    private static async Task ReturnAsync(TicketReceivedContext context)
    {
        // Nothing may sign in through the handler, whatever follows.
        context.HandleResponse();
        var account = ProviderAccount.Read(ConsumerProviders.NameOf(context.Scheme.Name),
            type => context.Principal?.FindFirstValue(type),
            email => EmailAddressRule.IsOneEmailAddress(email, Consumer.EmailLength));
        if (account is null)
        {
            Fail(context.HttpContext, context.Scheme, reason: null);
            return;
        }

        var services = context.HttpContext.RequestServices;
        var pendings = services.GetRequiredService<PendingProviders>();
        var result = await services.GetRequiredService<ISender>()
            .Send(new ReturnFromProviderCommand(account), context.HttpContext.RequestAborted);
        if (!result.TryGetValue(out var returned))
            throw new InvalidOperationException("Returning from a provider has no expected failure.");

        switch (returned.Outcome)
        {
            case ProviderOutcome.SignedIn:
                ConsumerCookie.Session.Write(context.Response, returned.Token!);
                var pending = pendings.Find();
                if (pending is null || pending.IsSameAs(account))
                {
                    ConsumerCookie.Provider.DeleteIfSent(context.HttpContext);
                    context.Response.Redirect(StorefrontPages.SignedIn);
                }
                else
                {
                    context.Response.Redirect(StorefrontPages.Finish);
                }

                break;
            case ProviderOutcome.NotKnown:
                pendings.Keep(account);
                context.Response.Redirect(StorefrontPages.Finish);
                break;
            case ProviderOutcome.BelongsToAnother:
                context.Response.Redirect(StorefrontPages.ProviderTaken);
                break;
            default:
                throw new InvalidOperationException($"Unknown outcome {returned.Outcome}.");
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Signing in with {Provider} failed: {ExceptionType}")]
    private static partial void LogFailure(ILogger logger, string provider, string? exceptionType);
}
