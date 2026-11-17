using DarkVessels.Infrastructure.Operations;
using DarkVessels.Infrastructure.Providers;

namespace DarkVessels.Infrastructure.IntegrationTests.Providers;

public sealed class ProviderRetryPolicyTests
{
    [Theory]
    [InlineData(DiagnosticKind.ProviderUnavailable)]
    [InlineData(DiagnosticKind.RequestTimedOut)]
    [InlineData(DiagnosticKind.RateLimited)]
    public void TryGetDelay_WhenTransientFailureAndRetriesRemain_UsesBoundedExponentialBackoff(
        DiagnosticKind kind)
    {
        var policy = new ProviderRetryPolicy(
            maximumRetries: 2,
            initialDelay: TimeSpan.FromSeconds(30));

        Assert.True(policy.TryGetDelay(kind, completedRetries: 0, out var firstDelay));
        Assert.True(policy.TryGetDelay(kind, completedRetries: 1, out var secondDelay));
        Assert.False(policy.TryGetDelay(kind, completedRetries: 2, out _));
        Assert.Equal(TimeSpan.FromSeconds(30), firstDelay);
        Assert.Equal(TimeSpan.FromSeconds(60), secondDelay);
    }

    [Theory]
    [InlineData(DiagnosticKind.RequestRejected)]
    [InlineData(DiagnosticKind.AuthenticationOrConfiguration)]
    [InlineData(DiagnosticKind.MalformedResponse)]
    public void TryGetDelay_WhenFailureIsNotTransient_RefusesRetry(DiagnosticKind kind)
    {
        var policy = new ProviderRetryPolicy(
            maximumRetries: 2,
            initialDelay: TimeSpan.FromSeconds(30));

        Assert.False(policy.TryGetDelay(kind, completedRetries: 0, out _));
    }

    [Theory]
    [InlineData(0, 30)]
    [InlineData(3, 0)]
    [InlineData(3, 301)]
    public void Constructor_WhenThePolicyExceedsItsSafeBounds_RejectsIt(
        int maximumRetries,
        int initialDelaySeconds)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ProviderRetryPolicy(
            maximumRetries,
            TimeSpan.FromSeconds(initialDelaySeconds)));
    }
}
