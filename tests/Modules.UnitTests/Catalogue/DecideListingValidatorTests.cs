using Origin.Modules.Catalogue.Features.DecideListing;

namespace Origin.Modules.UnitTests.Catalogue;

public sealed class DecideListingValidatorTests
{
    private const string Reason = "0123456789";

    [Theory]
    [InlineData("passed", null, null)]
    [InlineData("refused", "01234\n56789", null)]
    [InlineData("published", Reason, "decision_invalid")]
    [InlineData("refused", "  012345678  ", "reason_invalid")]
    [InlineData("passed", Reason, "reason_invalid")]
    public void ADecisionTakesOnlyWhatBelongsToIt(string decision, string? reason, string? problem)
    {
        var command = new DecideListingCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, decision, reason);

        var result = new DecideListingValidator().Validate(command);

        Assert.Equal(problem is null ? [] : [problem], result.Errors.Select(error => error.ErrorCode));
    }
}
