using DarkVessels.Infrastructure.Operations;

namespace DarkVessels.Infrastructure.Providers;

/// <summary>
/// Explicit, bounded retry policy for the controlled live-acquisition seam.
/// Only closed transient provider outcomes are eligible; authentication,
/// rejected requests, and malformed responses are terminal by design.
/// </summary>
public sealed class ProviderRetryPolicy
{
    private const int MaximumSupportedRetries = 2;
    private static readonly TimeSpan MaximumInitialDelay = TimeSpan.FromMinutes(5);

    public ProviderRetryPolicy(int maximumRetries, TimeSpan initialDelay)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumRetries);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maximumRetries, MaximumSupportedRetries);
        if (initialDelay <= TimeSpan.Zero || initialDelay > MaximumInitialDelay)
        {
            throw new ArgumentOutOfRangeException(
                nameof(initialDelay),
                "The initial retry delay must be positive and no more than five minutes.");
        }

        MaximumRetries = maximumRetries;
        InitialDelay = initialDelay;
    }

    public int MaximumRetries { get; }

    public TimeSpan InitialDelay { get; }

    /// <summary>
    /// Returns the next exponential delay only while a configured retry
    /// remains. The completed count is the durable count on the investigation,
    /// rather than an in-memory delivery counter.
    /// </summary>
    public bool TryGetDelay(
        DiagnosticKind kind,
        int completedRetries,
        out TimeSpan retryDelay)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(completedRetries);

        retryDelay = default;
        if (!IsRetryable(kind) || completedRetries >= MaximumRetries)
        {
            return false;
        }

        retryDelay = InitialDelay * (1 << completedRetries);
        return true;
    }

    private static bool IsRetryable(DiagnosticKind kind) => kind is
        DiagnosticKind.ProviderUnavailable or
        DiagnosticKind.RequestTimedOut or
        DiagnosticKind.RateLimited;
}
