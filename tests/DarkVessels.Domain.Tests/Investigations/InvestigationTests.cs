using DarkVessels.Domain.Investigations;

namespace DarkVessels.Domain.Tests.Investigations;

public sealed class InvestigationTests
{
    [Fact]
    public void StartAcquiring_WhenQueued_TransitionsAndRecordsTimestamp()
    {
        var expectedTimestamp = new DateTimeOffset(2026, 11, 2, 12, 0, 0, TimeSpan.Zero);
        var investigation = Investigation.CreateQueued();

        investigation.StartAcquiring(new FixedTimeProvider(expectedTimestamp));

        Assert.Equal(InvestigationState.Acquiring, investigation.State);
        Assert.Equal(expectedTimestamp, investigation.AcquiringAtUtc);
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
