using Origin.BuildingBlocks.Auditing;

namespace Origin.BuildingBlocks.UnitTests.Auditing;

public sealed class AuditChangesTests
{
    [Fact]
    public void RefusesAFieldThatIsNotListed() =>
        Assert.Throws<ArgumentException>(() => new AuditChanges("status").Add("password_hash", null, "value"));
}