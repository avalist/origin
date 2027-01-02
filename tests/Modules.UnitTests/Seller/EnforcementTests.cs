using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.RecordEnforcement;

namespace Origin.Modules.UnitTests.Seller;

/// <summary>The rules of the actions in US-032 to US-035.</summary>
public sealed class EnforcementTests
{
    private const string Text = "0123456789";
    private static readonly DateTimeOffset Now = new(2026, 12, 31, 3, 0, 0, TimeSpan.Zero);
    private static readonly Guid Operator = Guid.NewGuid();

    [Theory]
    [InlineData("warning", "brand", false, true)]
    [InlineData("restriction", "storefront", false, true)]
    [InlineData("restriction", "product", true, true)]
    [InlineData("termination", "brand", false, true)]
    [InlineData("termination", "product", true, false)]
    [InlineData("termination", "storefront", false, false)]
    [InlineData("restriction", "product", false, false)]
    [InlineData("warning", "brand", true, false)]
    [InlineData("deletion", "brand", false, false)]
    [InlineData("warning", null, false, false)]
    public void AnActionFitsItsTarget(string kind, string? target, bool hasProduct, bool isPossible)
    {
        var command = new RecordEnforcementCommand(
            Guid.NewGuid(), kind, target!, hasProduct ? Guid.NewGuid() : null, Text, Text);

        var result = new RecordEnforcementValidator().Validate(command);

        Assert.Equal(isPossible ? [] : ["enforcement_invalid"], result.Errors.Select(error => error.ErrorCode));
    }

    [Theory]
    [InlineData("warning", "update", true, true)]
    [InlineData("restriction", "update", true, true)]
    [InlineData("termination", "update", true, false)]
    [InlineData("restriction", "update", false, false)]
    [InlineData("restriction", "brand", true, false)]
    public void ExactlyAnActionOnAnUpdateNamesIt(string kind, string target, bool hasUpdate, bool isPossible) =>
        Assert.Equal(isPossible, EnforcementAction.IsPossible(kind, target, null, hasUpdate ? Guid.NewGuid() : null));

    [Theory]
    [InlineData(1000, 2000, null)]
    [InlineData(1001, 10, "reason_invalid")]
    [InlineData(10, 2001, "note_invalid")]
    [InlineData(10, 9, "note_invalid")]
    public void TheNoteCanBeLongerThanTheReason(int reason, int note, string? problem)
    {
        var command = new RecordEnforcementCommand(
            Guid.NewGuid(), "warning", "brand", null, new string('a', reason), new string('a', note));

        var result = new RecordEnforcementValidator().Validate(command);

        Assert.Equal(problem is null ? [] : [problem], result.Errors.Select(error => error.ErrorCode));
    }

    [Fact]
    public void AnActionIsLiftedOnceAndAWarningNever()
    {
        var restriction = Taken("restriction");
        Assert.True(restriction.Lift($" {Text} ", Operator, Now).IsSuccess);
        Assert.Equal((Operator, Now, Text), (restriction.LiftedBy, restriction.LiftedAt, restriction.LiftReason));

        Assert.Equal("enforcement_ended", restriction.Lift("Another reason", Guid.NewGuid(), Now.AddDays(1)).Errors[0].Code);
        Assert.Equal((Operator, Now, Text), (restriction.LiftedBy, restriction.LiftedAt, restriction.LiftReason));
        Assert.Equal("enforcement_ended", Taken("warning").Lift(Text, Operator, Now).Errors[0].Code);
    }

    private static EnforcementAction Taken(string kind) =>
        new() { Id = Guid.NewGuid(), Kind = kind, Target = "brand", Reason = Text, Note = Text, CreatedAt = Now };
}
