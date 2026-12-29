using Origin.Modules.Identity.Domain;

namespace Origin.Modules.UnitTests.Identity;

public sealed class TotpTests
{
    [Fact]
    public void AuthenticatorCodesFollowRfc6238()
    {
        const long unixTime = 1111111109;
        const string secret = "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ";

        Assert.Equal(unixTime / 30, Totp.Match(secret, "081804", DateTimeOffset.FromUnixTimeSeconds(unixTime)));
    }
}
