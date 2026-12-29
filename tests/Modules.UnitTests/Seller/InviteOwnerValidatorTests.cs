using Origin.Modules.Seller.Features.InviteOwner;

namespace Origin.Modules.UnitTests.Seller;

/// <summary>US-008: what an operator must give to invite an owner.</summary>
public sealed class InviteOwnerValidatorTests
{
    [Theory]
    [InlineData("owner@example.test", null, null)]
    [InlineData(" owner@example.test ", "Synthetic ownership change", null)]
    [InlineData("", null, "email_invalid")]
    [InlineData("not-an-address", null, "email_invalid")]
    [InlineData("Name <a@example.test>", null, "email_invalid")]
    [InlineData("owner@example.test", "short", "reason_invalid")]
    [InlineData("owner@example.test", "Replace owner old@example.test", "reason_invalid")]
    public void AnInvitationNeedsOneAddressAndAReasonWithoutOne(string email, string? reason, string? problem)
    {
        string[] expected = problem is null ? [] : [problem];

        Assert.Equal(expected, new InviteOwnerValidator()
            .Validate(new InviteOwnerCommand(email, reason)).Errors.Select(error => error.ErrorCode));
    }
}
