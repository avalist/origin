using Origin.Modules.Identity.Domain;

namespace Origin.Modules.UnitTests.Identity;

/// <summary>US-072-AC02: which email of a provider counts as confirmed.</summary>
public sealed class ProviderAccountTests
{
    [Theory]
    [InlineData("google", "email_verified", "true", true)]
    [InlineData("google", "email_verified", "false", false)]
    [InlineData("google", "xms_edov", "true", false)]
    [InlineData("microsoft", "xms_edov", "true", true)]
    [InlineData("microsoft", "xms_edov", "1", true)]
    [InlineData("microsoft", "xms_edov", "0", false)]
    [InlineData("microsoft", "email_verified", "true", false)]
    [InlineData("line", "email_verified", "true", false)]
    [InlineData("facebook", "email_verified", "true", false)]
    public void AnEmailCountsOnlyIfItsProviderSaysThatItCheckedIt(string provider, string claim, string value, bool counts)
    {
        var account = Read(provider, ("sub", "user-1"), ("email", "Someone@Example.test"), (claim, value));

        Assert.Equal(counts ? "someone@example.test" : null, account!.Email);
    }

    [Fact]
    public void AnAnswerWithoutAUserIdIsNoAccount()
    {
        Assert.Null(Read("google", ("email", "someone@example.test"), ("email_verified", "true")));
        Assert.Null(Read("google", ("sub", new string('x', 256))));
    }

    private static ProviderAccount? Read(string provider, params (string Name, string Value)[] claims) =>
        ProviderAccount.Read(provider, name => claims.FirstOrDefault(claim => claim.Name == name).Value, _ => true);
}
