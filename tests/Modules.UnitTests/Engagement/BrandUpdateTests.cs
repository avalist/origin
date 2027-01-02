using System.Globalization;
using Origin.Modules.Engagement.Domain;
using Origin.Modules.Engagement.Features.PublishUpdate;

namespace Origin.Modules.UnitTests.Engagement;

/// <summary>US-058: what a brand can write, and which day it counts for. A day in Bangkok starts at 17:00 UTC.</summary>
public sealed class BrandUpdateTests
{
    [Theory]
    [InlineData(1, "", true)]
    [InlineData(500, "", true)]
    [InlineData(500, " \n", true)]
    [InlineData(498, "\nก", true)]
    [InlineData(501, "", false)]
    [InlineData(0, " \n", false)]
    [InlineData(10, "\0", false)]
    public void TheTextHasOneTo500CharactersWithoutTheSpaceAroundIt(int letters, string end, bool isValid)
    {
        var result = new PublishUpdateValidator().Validate(new PublishUpdateCommand(new string('ช', letters) + end, null));

        Assert.Equal(isValid ? [] : ["update_text_invalid"], result.Errors.Select(error => error.ErrorCode));
    }

    [Theory]
    [InlineData("2027-01-10T16:59:59Z", "2027-01-09T17:00:00Z")]
    [InlineData("2027-01-10T17:00:00Z", "2027-01-10T17:00:00Z")]
    public void ADayBeginsAtMidnightInBangkok(string now, string start) =>
        Assert.Equal(At(start), BrandUpdate.StartOfDay(At(now)));

    private static DateTimeOffset At(string time) => DateTimeOffset.Parse(time, CultureInfo.InvariantCulture);
}
