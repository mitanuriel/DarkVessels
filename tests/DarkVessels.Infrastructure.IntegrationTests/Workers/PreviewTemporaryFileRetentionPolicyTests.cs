using DarkVessels.Infrastructure.Workers;

namespace DarkVessels.Infrastructure.IntegrationTests.Workers;

public sealed class PreviewTemporaryFileRetentionPolicyTests
{
    [Fact]
    public void CreatePolicy_WhenAgeAndSweepAreSafe_ExposesTheConfiguredValues()
    {
        var policy = new PreviewTemporaryFileRetentionPolicy(
            temporaryFileMaximumAge: TimeSpan.FromHours(24),
            sweepInterval: TimeSpan.FromHours(1));

        Assert.Equal(TimeSpan.FromHours(24), policy.TemporaryFileMaximumAge);
        Assert.Equal(TimeSpan.FromHours(1), policy.SweepInterval);
    }

    [Theory]
    [InlineData(0, 60)]
    [InlineData(60, 0)]
    [InlineData(31 * 24 * 60, 60)]
    [InlineData(24 * 60, 25 * 60 * 60)]
    public void CreatePolicy_WhenAgeOrSweepExceedsTheSafeBounds_RejectsIt(
        int maximumAgeMinutes,
        int sweepSeconds)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PreviewTemporaryFileRetentionPolicy(
            TimeSpan.FromMinutes(maximumAgeMinutes),
            TimeSpan.FromSeconds(sweepSeconds)));
    }
}
