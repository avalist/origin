using Origin.Modules.Seller.Features.DecideSubmission;

namespace Origin.Modules.UnitTests.Seller;

public sealed class DecideSubmissionValidatorTests
{
    private const string Reason = "0123456789";

    [Theory]
    [InlineData("approved", null, null)]
    [InlineData("rejected", Reason, null)]
    [InlineData("submitted", Reason, "decision_invalid")]
    [InlineData("correction_required", "  012345678  ", "reason_invalid")]
    [InlineData("rejected", null, "reason_invalid")]
    [InlineData("rejected", "01234\n56789", null)]
    [InlineData("rejected", "01234\u000056789", "reason_invalid")]
    [InlineData("approved", Reason, "reason_invalid")]
    public void ADecisionTakesOnlyWhatBelongsToIt(string decision, string? reason, string? problem)
    {
        var command = new DecideSubmissionCommand(1, decision, reason);

        var result = new DecideSubmissionValidator().Validate(command);

        Assert.Equal(problem is null ? [] : [problem], result.Errors.Select(error => error.ErrorCode));
    }
}
