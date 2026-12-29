using FluentValidation;
using Origin.Modules.Operations.Domain;
using Origin.Modules.Operations.Features.ApproveStage;
using Origin.Modules.Operations.Features.PauseStage;
using Origin.Modules.Operations.Features.ReopenStage;
using Origin.Modules.Operations.Features.RevokeStage;

namespace Origin.Modules.UnitTests.Operations;

/// <summary>US-062: what a stage change must state. StageControlTests checks that the API applies it.</summary>
public sealed class StageValidatorTests
{
    private const string Reason = "Ticket 7: synthetic change";

    private static readonly DateOnly Today = StageDecision.Today(TimeProvider.System.GetUtcNow());

    private static readonly ApproveStageCommand Approval = new(
        null, 0, ["L1"], "policy-1", "Test Founder", Today.AddDays(-1), "evidence-1", null) { Activity = "visitor_events" };

    [Fact]
    public void AnApprovalNeedsKnownGatesAPolicyAndAPastAuthorization()
    {
        var validator = new ApproveStageValidator(TimeProvider.System);

        Assert.Empty(Codes(validator, Approval));
        // A field that is missing from the request body is null.
        Assert.Equal(["gates_invalid"], Codes(validator, Approval with { Gates = null! }));
        Assert.Equal(["gates_invalid"], Codes(validator, Approval with { Gates = ["L3"] }));
        Assert.Equal(["gates_invalid"], Codes(validator, Approval with { Gates = ["L1", "L1"] }));
        Assert.Equal(["policy_version_required"], Codes(validator, Approval with { PolicyVersion = null! }));
        Assert.Equal(["authorized_on_invalid"], Codes(validator, Approval with { AuthorizedOn = Today.AddDays(2) }));
        Assert.Equal(["ends_on_invalid"], Codes(validator, Approval with { EndsOn = Today.AddDays(-2) }));
        Assert.Equal(["founder_name_required"], Codes(validator, Approval with { FounderName = "a\0b" }));
    }

    [Fact]
    public void APauseOrRevocationNeedsAReasonAndAnAllowedScope()
    {
        var pause = new PauseStageCommand(null, Reason, null) { Activity = "visitor_events" };

        Assert.Empty(Codes(new PauseStageValidator(), pause));
        Assert.Equal(["brand_not_allowed"], Codes(new PauseStageValidator(), pause with { BrandId = Guid.NewGuid() }));
        Assert.Equal(["reason_invalid"], Codes(new PauseStageValidator(), pause with { Reason = "too short" }));
        Assert.Equal(["reason_invalid"], Codes(new PauseStageValidator(), pause with { Reason = new string('r', 301) }));
        Assert.Equal(["reason_invalid"],
            Codes(new RevokeStageValidator(), new RevokeStageCommand(null, 0, null!) { Activity = "visitor_events" }));
    }

    [Fact]
    public void PausingCaseAccessNeedsAnAlternateChannel()
    {
        var validator = new PauseStageValidator();
        var pause = new PauseStageCommand(null, Reason, null) { Activity = "complaint_access" };

        Assert.Equal(["alternate_channel_required"], Codes(validator, pause));
        Assert.Equal(["alternate_channel_required"], Codes(validator, pause with { AlternateChannel = "  " }));
        Assert.Empty(Codes(validator, pause with { AlternateChannel = "Synthetic phone line" }));
    }

    [Fact]
    public void ReopeningNeedsTheFoundersNameDateAndEvidence()
    {
        var reopening = new ReopenStageCommand(null, 1, Reason, null!, default, null!) { Activity = "visitor_events" };

        Assert.Equal(["authorized_on_invalid", "evidence_required", "founder_name_required"],
            Codes(new ReopenStageValidator(TimeProvider.System), reopening));
    }

    private static IEnumerable<string> Codes<T>(AbstractValidator<T> validator, T command) =>
        validator.Validate(command).Errors.Select(error => error.ErrorCode).Order(StringComparer.Ordinal);
}
