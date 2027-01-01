namespace CloudManager.Infrastructure.OracleCloud;

public sealed class ProfileResolverTests
{
    // An unknown profile fails before any SDK call with a message naming the profile
    [Fact]
    public void UnknownProfileThrowsInvalidOperation()
    {
        var profile = "cloudmanager-test-" + Guid.NewGuid().ToString("N");
        var ex = Assert.Throws<InvalidOperationException>(() => ProfileResolver.Resolve(profile, null, null));

        Assert.Contains(profile, ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void UnknownProfileHasNoValues()
    {
        Assert.Null(ProfileResolver.GetProfileValue("cloudmanager-test-" + Guid.NewGuid().ToString("N"), "tenancy"));
    }
}
