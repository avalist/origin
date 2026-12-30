using Origin.Modules.Catalogue.Features.DecideListing;

namespace Origin.Modules.UnitTests.Catalogue;

public sealed class DecideListingValidatorTests
{
    private const string Reason = "0123456789";

    [Theory]
    [InlineData("approved", null, true, null)]
    [InlineData("rejected", "01234\n56789", false, null)]
    [InlineData("recalled", Reason, false, "decision_invalid")]
    [InlineData("correction_required", "  012345678  ", false, "reason_invalid")]
    [InlineData("approved", Reason, false, "reason_invalid")]
    [InlineData("rejected", Reason, true, "ends_on_invalid")]
    public void ADecisionTakesOnlyWhatBelongsToIt(string decision, string? reason, bool hasLastDay, string? problem)
    {
        var command = new DecideListingCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, decision, reason,
            hasLastDay ? new DateOnly(2027, 7, 1) : null);

        var result = new DecideListingValidator().Validate(command);

        Assert.Equal(problem is null ? [] : [problem], result.Errors.Select(error => error.ErrorCode));
    }
}
