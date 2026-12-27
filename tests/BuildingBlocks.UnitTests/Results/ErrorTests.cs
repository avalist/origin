using Origin.BuildingBlocks.Results;

namespace Origin.BuildingBlocks.UnitTests.Results;

public sealed class ErrorTests
{
    [Fact]
    public void FactoriesSetTheMatchingType()
    {
        Assert.Equal(ErrorType.Unexpected, Error.Unexpected("code", "message").Type);
        Assert.Equal(ErrorType.Validation, Error.Validation("code", "message").Type);
        Assert.Equal(ErrorType.Unauthorized, Error.Unauthorized("code", "message").Type);
        Assert.Equal(ErrorType.Forbidden, Error.Forbidden("code", "message").Type);
        Assert.Equal(ErrorType.NotFound, Error.NotFound("code", "message").Type);
        Assert.Equal(ErrorType.Conflict, Error.Conflict("code", "message").Type);
        Assert.Equal(ErrorType.RateLimited, Error.RateLimited("code", "message").Type);
    }

    [Fact]
    public void ValidationKeepsTheField() =>
        Assert.Equal("email", Error.Validation("email_invalid", "Enter a valid email address", "email").Field);
}
