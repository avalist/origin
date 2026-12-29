using Origin.Modules.Seller.Features.DecideSubmission;

namespace Origin.Modules.UnitTests.Seller;

public sealed class DecideSubmissionValidatorTests
{
    private const string Reason = "0123456789";

    [Theory]
    [InlineData("approved", null, true, null)]
    [InlineData("rejected", Reason, false, null)]
    [InlineData("submitted", Reason, false, "decision_invalid")]
    [InlineData("correction_required", "  012345678  ", false, "reason_invalid")]
    [InlineData("rejected", null, false, "reason_invalid")]
    [InlineData("rejected", "01234\n56789", false, null)]
    [InlineData("rejected", "01234\u000056789", false, "reason_invalid")]
    [InlineData("approved", Reason, false, "reason_invalid")]
    [InlineData("rejected", Reason, true, "ends_on_invalid")]
    public void ADecisionTakesOnlyWhatBelongsToIt(string decision, string? reason, bool hasLastDay, string? problem)
    {
        var command = new DecideSubmissionCommand(1, decision, reason, hasLastDay ? new DateOnly(2027, 7, 1) : null);

        var result = new DecideSubmissionValidator().Validate(command);

        Assert.Equal(problem is null ? [] : [problem], result.Errors.Select(error => error.ErrorCode));
    }
}
