using Microsoft.Extensions.Configuration;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Operations.Domain;
using Origin.Modules.Operations.Infrastructure;

namespace Origin.Modules.UnitTests.Operations;

/// <summary>TF-22: when an activity is allowed. ActivityGateTests checks that the gate reads the right states.</summary>
public sealed class StageDecisionTests
{
    private static readonly DateOnly Today = new(2030, 6, 15);
    private static readonly DateTimeOffset Now = new(2030, 6, 15, 5, 0, 0, TimeSpan.Zero);
    private static readonly Guid Operator = Guid.NewGuid();

    [Fact]
    public void EveryActivityIsDeniedUntilItIsApproved()
    {
        foreach (var activity in Activity.All)
        {
            Assert.Equal("not_approved", Decide(activity, whole: null));
            Assert.Null(Decide(activity, Approved(activity)));
        }
    }

    [Fact]
    public void ARevokedApprovalDeniesEvenAfterAPauseIsLifted()
    {
        var state = Approved(Activity.VisitorEvents);
        Pause(state);
        state.Revoke("Synthetic reason", Operator, Now);
        Reopen(state);

        Assert.Equal("revoked", Decide(Activity.VisitorEvents, state));
        state.Approve(Approval(), Operator);
        Assert.Null(Decide(Activity.VisitorEvents, state));
    }

    [Fact]
    public void AnApprovalIsValidThroughItsLastDayInThailand()
    {
        var state = Approved(Activity.VisitorEvents, endsOn: Today);
        // Midnight in Thailand is 17:00 UTC.
        var midnight = new DateTimeOffset(2030, 6, 15, 17, 0, 0, TimeSpan.Zero);

        Assert.Null(Decide(Activity.VisitorEvents, state, now: midnight.AddSeconds(-1)));
        Assert.Equal("expired", Decide(Activity.VisitorEvents, state, now: midnight));
    }

    [Fact]
    public void AWholeApprovalCoversEveryBrandThatIsNotPaused()
    {
        var whole = Approved(Activity.BrandOnboarding);
        var paused = StageState.Create(Activity.BrandOnboarding.Code, Guid.NewGuid());
        Pause(paused);

        Assert.Equal("brand_paused", Decide(Activity.BrandOnboarding, whole, paused));
        Assert.Null(Decide(Activity.BrandOnboarding, whole, brand: null));
    }

    [Fact]
    public void AWholePauseWinsOverABrandApproval()
    {
        var whole = StageState.Create(Activity.BrandOnboarding.Code, brandId: null);
        Pause(whole);
        var brand = Approved(Activity.BrandOnboarding, brandId: Guid.NewGuid());

        Assert.Equal("paused", Decide(Activity.BrandOnboarding, whole, brand));
    }

    [Fact]
    public void AnApprovalForAnotherEnvironmentOrPeriodAllowsNothing()
    {
        var whole = Approved(Activity.BrandOnboarding);
        var brand = Approved(Activity.BrandOnboarding, brandId: Guid.NewGuid());
        var elsewhere = Settings(environment: "other");
        var restored = Settings(period: "period-2");

        Assert.Equal("other_environment", Decide(Activity.BrandOnboarding, whole, settings: elsewhere));
        Assert.Equal("other_environment", Decide(Activity.BrandOnboarding, whole, brand, elsewhere));
        Assert.Equal("earlier_period", Decide(Activity.BrandOnboarding, whole, settings: restored));
        Assert.Equal("earlier_period", Decide(Activity.BrandOnboarding, whole, brand, restored));
    }

    [Fact]
    public void ARestoredPauseStillAppliesInANewPeriod()
    {
        var restored = Settings(period: "period-2");
        var state = Approved(Activity.VisitorEvents);
        Pause(state);
        Assert.Equal("paused", Decide(Activity.VisitorEvents, state, settings: restored));

        // An approval in the new period does not lift it either.
        state.Approve(Approval(period: "period-2"), Operator);
        Assert.Equal("paused", Decide(Activity.VisitorEvents, state, settings: restored));
        Reopen(state);
        Assert.Null(Decide(Activity.VisitorEvents, state, settings: restored));
    }

    [Theory]
    [InlineData("on", "period-1", "recovery_hold")]
    [InlineData("off", null, "settings_invalid")]
    public void AHoldOrBadSettingsDenyEveryActivity(string hold, string? period, string reason)
    {
        foreach (var activity in Activity.All)
            Assert.Equal(reason, Decide(activity, Approved(activity), settings: Settings(hold, period)));
    }

    [Fact]
    public void TheCaseAccessSettingLetsThroughOnlyApprovedCaseAccess()
    {
        var settings = Settings(hold: "except_case_access");

        Assert.Null(Decide(Activity.ComplaintAccess, Approved(Activity.ComplaintAccess), settings: settings));
        Assert.Equal("not_approved", Decide(Activity.AppealAccess, whole: null, settings: settings));
        Assert.Equal("recovery_hold",
            Decide(Activity.VisitorEvents, Approved(Activity.VisitorEvents), settings: settings));
    }

    /// <summary>The label of the denial, or null when the activity is allowed.</summary>
    private static string? Decide(
        Activity activity, StageState? whole, StageState? brand = null, RecoverySettings? settings = null,
        DateTimeOffset? now = null) =>
        StageDecision.Evaluate(activity, whole, brand, settings ?? Settings(), StageDecision.Today(now ?? Now))?.Label();

    private static StageState Approved(Activity activity, Guid? brandId = null, DateOnly? endsOn = null)
    {
        var state = StageState.Create(activity.Code, brandId);
        state.Approve(Approval(endsOn: endsOn), Operator);
        return state;
    }

    private static StageApproval Approval(string period = "period-1", DateOnly? endsOn = null) => new()
    {
        Environment = "test", RecoveryPeriod = period, Gates = ["L1", "L2"], PolicyVersion = "policy-1",
        FounderName = "Test Founder", AuthorizedOn = Today, EvidenceReference = "evidence-1", EndsOn = endsOn,
        ApprovedAt = Now
    };

    private static void Pause(StageState state) =>
        state.PauseWith(new StagePause { Reason = "Synthetic reason", PausedAt = Now }, Operator);

    private static void Reopen(StageState state) =>
        state.Reopen(new FounderAuthorization("Test Founder", Today, "evidence-2"), "Synthetic reason", Operator, Now);

    private static RecoverySettings Settings(
        string hold = "off", string? period = "period-1", string environment = "test") =>
        RecoverySettings.Read(new ConfigurationBuilder().AddInMemoryCollection(
        [
            new(RecoverySettings.HoldKey, hold), new(RecoverySettings.PeriodKey, period),
            new(RecoverySettings.EnvironmentKey, environment)
        ]).Build());
}
