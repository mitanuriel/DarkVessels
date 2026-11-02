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

    [Fact]
    public void MarkFailed_WhenAcquiring_TransitionsToFailedAndRecordsTerminalTimestamp()
    {
        var acquiringTimestamp = new DateTimeOffset(2026, 11, 2, 12, 0, 0, TimeSpan.Zero);
        var terminalTimestamp = acquiringTimestamp.AddMinutes(2);
        var investigation = Investigation.CreateQueued();

        investigation.StartAcquiring(new FixedTimeProvider(acquiringTimestamp));
        investigation.MarkFailed(new FixedTimeProvider(terminalTimestamp));

        Assert.Equal(InvestigationState.Failed, investigation.State);
        Assert.Equal(terminalTimestamp, investigation.TerminalAtUtc);
    }

    [Fact]
    public void MarkNoData_WhenAcquiring_TransitionsToNoDataAndRecordsTerminalTimestamp()
    {
        var acquiringTimestamp = new DateTimeOffset(2026, 11, 2, 12, 0, 0, TimeSpan.Zero);
        var terminalTimestamp = acquiringTimestamp.AddMinutes(2);
        var investigation = Investigation.CreateQueued();

        investigation.StartAcquiring(new FixedTimeProvider(acquiringTimestamp));
        investigation.MarkNoData(new FixedTimeProvider(terminalTimestamp));

        Assert.Equal(InvestigationState.NoData, investigation.State);
        Assert.Equal(terminalTimestamp, investigation.TerminalAtUtc);
    }

    [Fact]
    public void StartAcquiring_WhenTerminal_RejectsTheTransition()
    {
        var clock = new FixedTimeProvider(new DateTimeOffset(2026, 11, 2, 12, 0, 0, TimeSpan.Zero));
        var investigation = Investigation.CreateQueued();
        investigation.StartAcquiring(clock);
        investigation.MarkFailed(clock);

        var exception = Assert.Throws<InvalidOperationException>(() => investigation.StartAcquiring(clock));

        Assert.Equal("Terminal investigations cannot transition.", exception.Message);
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
