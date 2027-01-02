using System.Diagnostics.Metrics;

namespace Origin.BuildingBlocks.Security;

public enum SignInOutcome
{
    Success,
    Failed
}

public enum DenialReason
{
    Unauthenticated,
    PermissionDenied
}

/// <summary>What happened with a consumer account. Consumers have no audit records, so these counts are all there is.</summary>
public enum ConsumerStep
{
    CodeRequested,
    CodeRefused,
    CodeLimited,
    SignedIn,
    ProviderFailed,
    Opened,
    Deleted
}

/// <summary>Security counters. Every label comes from a fixed list, so no submitted value can become one.</summary>
public sealed class SecurityMetrics
{
    public const string MeterName = "Origin.Security";

    private readonly Counter<long> _signIns;
    private readonly Counter<long> _denials;
    private readonly Counter<long> _rateLimited;
    private readonly Counter<long> _csrfRejected;
    private readonly Counter<long> _consumerAccounts;

    public SecurityMetrics(IMeterFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        var meter = factory.Create(MeterName);
        _signIns = meter.CreateCounter<long>("origin.auth.sign_ins");
        _denials = meter.CreateCounter<long>("origin.auth.denials");
        _rateLimited = meter.CreateCounter<long>("origin.auth.rate_limited");
        _csrfRejected = meter.CreateCounter<long>("origin.auth.csrf_rejected");
        _consumerAccounts = meter.CreateCounter<long>("origin.consumer.accounts");
    }

    public void SignIn(SignInOutcome outcome) =>
        _signIns.Add(1, Label("outcome", outcome == SignInOutcome.Success ? "success" : "failed"));

    public void Denied(DenialReason reason) =>
        _denials.Add(1, Label("reason", reason == DenialReason.Unauthenticated ? "unauthenticated" : "permission_denied"));

    public void RateLimited() => _rateLimited.Add(1);

    public void CsrfRejected() => _csrfRejected.Add(1);

    public void Consumer(ConsumerStep step) =>
        _consumerAccounts.Add(1, Label("step", step switch
        {
            ConsumerStep.CodeRequested => "code_requested",
            ConsumerStep.CodeRefused => "code_refused",
            ConsumerStep.CodeLimited => "code_limited",
            ConsumerStep.SignedIn => "signed_in",
            ConsumerStep.ProviderFailed => "provider_failed",
            ConsumerStep.Opened => "opened",
            ConsumerStep.Deleted => "deleted",
            _ => throw new ArgumentOutOfRangeException(nameof(step), step, "Unknown step.")
        }));

    private static KeyValuePair<string, object?> Label(string name, string value) => new(name, value);
}