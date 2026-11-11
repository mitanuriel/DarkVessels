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
    public void CompleteSucceeded_WhenProcessing_AttachesOneResultAndRecordsTerminalTimestamp()
    {
        var acquiringTimestamp = new DateTimeOffset(2026, 11, 11, 15, 0, 0, TimeSpan.Zero);
        var terminalTimestamp = acquiringTimestamp.AddSeconds(3);
        var result = InvestigationResult.Create(
            resultId: "fixture-result-s1-success",
            sourceMode: "fixture",
            sourceIdentifier: "fixture-s2-dk-001",
            acquiredAtUtc: new DateTimeOffset(2024, 9, 19, 10, 15, 0, TimeSpan.Zero),
            previewReference: "fixture://v1/previews/fixture-s1-demo.svg",
            processingSummary: "Simulated fixture processing; no vessel-detection model was run.",
            markerSetId: "markers-fixture-s1-success");
        var investigation = Investigation.CreateQueued(
            Guid.Parse("f116ecf4-1f8b-48b6-97aa-8b0d2a0856d4"),
            "fixture",
            "outcome-success-s1");

        investigation.StartAcquiring(new FixedTimeProvider(acquiringTimestamp));
        investigation.StartProcessing();
        investigation.CompleteSucceeded(new FixedTimeProvider(terminalTimestamp), result);

        Assert.Equal(InvestigationState.Succeeded, investigation.State);
        Assert.Equal(terminalTimestamp, investigation.TerminalAtUtc);
        Assert.Same(result, investigation.Result);
        Assert.Equal(investigation.Id, investigation.Result!.InvestigationId);
        Assert.Equal("fixture-s2-dk-001", investigation.Result!.SourceIdentifier);
        Assert.Equal("fixture://v1/previews/fixture-s1-demo.svg", investigation.Result.PreviewReference);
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
