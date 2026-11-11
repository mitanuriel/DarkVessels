using DarkVessels.Infrastructure.Operations;
using DarkVessels.Infrastructure.Workers;

namespace DarkVessels.Infrastructure.IntegrationTests.Workers;

public sealed class WorkerPolicyTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void CreateHeartbeatPolicy_WhenMaximumAgeIsNotPositive_RejectsTheUnsafeConfiguration(int seconds)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new WorkerHeartbeatPolicy("fixture-investigation-worker", TimeSpan.FromSeconds(seconds)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void CreateExecutionPolicy_WhenPollIntervalIsNotPositive_RejectsTheUnsafeConfiguration(int seconds)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new WorkerExecutionPolicy("fixture-investigation-worker", TimeSpan.FromSeconds(seconds)));
    }
}
