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

/// <summary>Security counters. Every label comes from a fixed list, so no submitted value can become one.</summary>
public sealed class SecurityMetrics
{
    public const string MeterName = "Origin.Security";

    private readonly Counter<long> _signIns;
    private readonly Counter<long> _denials;
    private readonly Counter<long> _rateLimited;
    private readonly Counter<long> _csrfRejected;

    public SecurityMetrics(IMeterFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        var meter = factory.Create(MeterName);
        _signIns = meter.CreateCounter<long>("origin.auth.sign_ins");
        _denials = meter.CreateCounter<long>("origin.auth.denials");
        _rateLimited = meter.CreateCounter<long>("origin.auth.rate_limited");
        _csrfRejected = meter.CreateCounter<long>("origin.auth.csrf_rejected");
    }

    public void SignIn(SignInOutcome outcome) =>
        _signIns.Add(1, Label("outcome", outcome == SignInOutcome.Success ? "success" : "failed"));

    public void Denied(DenialReason reason) =>
        _denials.Add(1, Label("reason", reason == DenialReason.Unauthenticated ? "unauthenticated" : "permission_denied"));

    public void RateLimited() => _rateLimited.Add(1);

    public void CsrfRejected() => _csrfRejected.Add(1);

    private static KeyValuePair<string, object?> Label(string name, string value) => new(name, value);
}