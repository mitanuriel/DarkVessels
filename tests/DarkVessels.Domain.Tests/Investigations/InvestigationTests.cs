using DarkVessels.Domain.Investigations;

namespace DarkVessels.Domain.Tests.Investigations;

public sealed class InvestigationTests
{
    [Fact]
    public void LifecycleTransitions_EmitChronologicallyOrderedSafeEventsWithOneOpaqueCorrelationId()
    {
        var investigationId = Guid.Parse("4dd5b383-c7f0-4f1e-83a7-9e4a45d8aeb3");
        var correlationId = Guid.Parse("6c45a9af-305f-49e7-a95e-8108b468e13c");
        var queuedAtUtc = new DateTimeOffset(2026, 11, 11, 19, 10, 0, TimeSpan.Zero);
        var acquiringAtUtc = queuedAtUtc.AddSeconds(2);
        var processingAtUtc = acquiringAtUtc.AddSeconds(3);
        var failedAtUtc = processingAtUtc.AddSeconds(5);
        var investigation = Investigation.CreateQueued(
            investigationId,
            correlationId,
            "fixture",
            "failure-timeout",
            new FixedTimeProvider(queuedAtUtc));

        investigation.StartAcquiring(new FixedTimeProvider(acquiringAtUtc));
        investigation.StartProcessing(new FixedTimeProvider(processingAtUtc));
        investigation.MarkFailed(
            new FixedTimeProvider(failedAtUtc),
            failureCategory: "timeout",
            safeMessageCode: "source_request_timed_out");

        Assert.NotEqual(investigation.Id, investigation.CorrelationId);
        Assert.Equal(correlationId, investigation.CorrelationId);
        Assert.Collection(
            investigation.Events,
            queued => AssertEvent(
                queued,
                sequence: 0,
                correlationId,
                queuedAtUtc,
                InvestigationState.Queued,
                failureCategory: null,
                safeMessageCode: null),
            acquiring => AssertEvent(
                acquiring,
                sequence: 1,
                correlationId,
                acquiringAtUtc,
                InvestigationState.Acquiring,
                failureCategory: null,
                safeMessageCode: null),
            processing => AssertEvent(
                processing,
                sequence: 2,
                correlationId,
                processingAtUtc,
                InvestigationState.Processing,
                failureCategory: null,
                safeMessageCode: null),
            failed => AssertEvent(
                failed,
                sequence: 3,
                correlationId,
                failedAtUtc,
                InvestigationState.Failed,
                failureCategory: "timeout",
                safeMessageCode: "source_request_timed_out"));
    }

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
    public void MarkFailed_WhenAcquiring_TransitionsToFailedAndRecordsOnlyNormalisedSafeDetails()
    {
        var acquiringTimestamp = new DateTimeOffset(2026, 11, 2, 12, 0, 0, TimeSpan.Zero);
        var terminalTimestamp = acquiringTimestamp.AddMinutes(2);
        var investigation = Investigation.CreateQueued();

        investigation.StartAcquiring(new FixedTimeProvider(acquiringTimestamp));
        investigation.MarkFailed(
            new FixedTimeProvider(terminalTimestamp),
            failureCategory: "timeout",
            safeMessageCode: "source_request_timed_out");

        Assert.Equal(InvestigationState.Failed, investigation.State);
        Assert.Equal(terminalTimestamp, investigation.TerminalAtUtc);
        Assert.Equal("timeout", investigation.FailureCategory);
        Assert.Equal("source_request_timed_out", investigation.SafeMessageCode);
        Assert.Null(investigation.Result);
    }

    [Fact]
    public void MarkFailed_WhenProcessing_TransitionsToFailedAndRecordsOnlyNormalisedSafeDetails()
    {
        var acquiringTimestamp = new DateTimeOffset(2026, 11, 11, 17, 20, 0, TimeSpan.Zero);
        var terminalTimestamp = acquiringTimestamp.AddSeconds(3);
        var investigation = Investigation.CreateQueued();

        investigation.StartAcquiring(new FixedTimeProvider(acquiringTimestamp));
        investigation.StartProcessing(new FixedTimeProvider(acquiringTimestamp.AddSeconds(1)));
        investigation.MarkFailed(
            new FixedTimeProvider(terminalTimestamp),
            failureCategory: "malformed_response",
            safeMessageCode: "source_response_invalid");

        Assert.Equal(InvestigationState.Failed, investigation.State);
        Assert.Equal(terminalTimestamp, investigation.TerminalAtUtc);
        Assert.Equal("malformed_response", investigation.FailureCategory);
        Assert.Equal("source_response_invalid", investigation.SafeMessageCode);
        Assert.Null(investigation.Result);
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
        investigation.StartProcessing(new FixedTimeProvider(acquiringTimestamp.AddSeconds(1)));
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
        investigation.MarkFailed(clock, "timeout", "source_request_timed_out");

        var exception = Assert.Throws<InvalidOperationException>(() => investigation.StartAcquiring(clock));

        Assert.Equal("Terminal investigations cannot transition.", exception.Message);
    }

    [Theory]
    [InlineData("", "source_request_timed_out")]
    [InlineData("timeout", "")]
    public void MarkFailed_WhenNormalisedFailureDetailsAreBlank_RejectsTheTransition(
        string failureCategory,
        string safeMessageCode)
    {
        var clock = new FixedTimeProvider(new DateTimeOffset(2026, 11, 11, 17, 10, 0, TimeSpan.Zero));
        var investigation = Investigation.CreateQueued();
        investigation.StartAcquiring(clock);

        Assert.Throws<ArgumentException>(() => investigation.MarkFailed(clock, failureCategory, safeMessageCode));

        Assert.Equal(InvestigationState.Acquiring, investigation.State);
        Assert.Null(investigation.FailureCategory);
        Assert.Null(investigation.SafeMessageCode);
        Assert.Null(investigation.TerminalAtUtc);
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private static void AssertEvent(
        InvestigationEvent @event,
        int sequence,
        Guid correlationId,
        DateTimeOffset occurredAtUtc,
        InvestigationState state,
        string? failureCategory,
        string? safeMessageCode)
    {
        Assert.Equal(sequence, @event.Sequence);
        Assert.Equal(correlationId, @event.CorrelationId);
        Assert.Equal(occurredAtUtc, @event.OccurredAtUtc);
        Assert.Equal(state, @event.State);
        Assert.Equal("fixture", @event.SourceMode);
        Assert.Equal(failureCategory, @event.FailureCategory);
        Assert.Equal(safeMessageCode, @event.SafeMessageCode);
    }
}
