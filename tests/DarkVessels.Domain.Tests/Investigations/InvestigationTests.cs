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
    public void RecordPerformanceEvidence_WhenTerminal_AttachesExplicitUnavailableAndMeasuredValues()
    {
        var investigationId = Guid.Parse("d95a5b9e-97c9-495c-bf11-85b95f37b7c5");
        var acquiringTimestamp = new DateTimeOffset(2026, 11, 17, 9, 0, 0, TimeSpan.Zero);
        var queuedTimestamp = acquiringTimestamp.AddSeconds(-2);
        var investigation = Investigation.CreateQueued(
            investigationId,
            Guid.Parse("1ef87ae1-6b80-456c-bf65-c55b848f7dc7"),
            "live",
            fixtureOutcome: null,
            new FixedTimeProvider(queuedTimestamp));
        investigation.StartAcquiring(new FixedTimeProvider(acquiringTimestamp));
        investigation.MarkNoData(new FixedTimeProvider(acquiringTimestamp.AddSeconds(3)));
        var evidence = InvestigationPerformanceEvidence.Create(new()
        {
            AcquisitionDuration = TimeSpan.FromMilliseconds(842),
            TotalJobDuration = TimeSpan.FromSeconds(3),
            QueueAge = investigation.TryGetQueueAge(),
            RetryCount = 0,
            TransferredOrProducedByteCount = 28668,
            MaximumPreviewWidthPixels = 256,
            MaximumPreviewHeightPixels = 256,
            MaximumPreviewBytes = 2 * 1024 * 1024,
            AcquisitionTimeout = TimeSpan.FromSeconds(90)
        });

        investigation.RecordPerformanceEvidence(evidence);

        Assert.Same(evidence, investigation.PerformanceEvidence);
        Assert.Equal(investigationId, evidence.InvestigationId);
        Assert.Null(evidence.CatalogueQueryDuration);
        Assert.Null(evidence.ProcessingDuration);
        Assert.Null(evidence.ProductCount);
        Assert.Equal(TimeSpan.FromMilliseconds(842), evidence.AcquisitionDuration);
        Assert.Equal(TimeSpan.FromSeconds(3), evidence.TotalJobDuration);
        Assert.Equal(TimeSpan.FromSeconds(2), evidence.QueueAge);
        Assert.Equal(0, evidence.RetryCount);
        Assert.Equal(28668, evidence.TransferredOrProducedByteCount);
        Assert.Equal(256, evidence.MaximumPreviewWidthPixels);
        Assert.Equal(TimeSpan.FromSeconds(90), evidence.AcquisitionTimeout);
    }

    [Fact]
    public void RecordPerformanceEvidence_WhenInvestigationIsNotTerminal_RejectsTheRecord()
    {
        var investigation = Investigation.CreateQueued();
        investigation.StartAcquiring(new FixedTimeProvider(
            new DateTimeOffset(2026, 11, 17, 9, 0, 0, TimeSpan.Zero)));

        var exception = Assert.Throws<InvalidOperationException>(() =>
            investigation.RecordPerformanceEvidence(InvestigationPerformanceEvidence.Create()));

        Assert.Contains("terminal", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Null(investigation.PerformanceEvidence);
    }

    [Fact]
    public void InvestigationPerformanceEvidence_WhenOnlySomeAcquisitionBoundsAreRecorded_RejectsThem()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            InvestigationPerformanceEvidence.Create(new() { MaximumPreviewWidthPixels = 256 }));

        Assert.Contains("together", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void InvestigationPerformanceEvidence_WhenAZeroProductOrByteCountWasObserved_PreservesIt()
    {
        var evidence = InvestigationPerformanceEvidence.Create(new()
        {
            ProductCount = 0,
            TransferredOrProducedByteCount = 0
        });

        Assert.Equal(0, evidence.ProductCount);
        Assert.Equal(0, evidence.TransferredOrProducedByteCount);
    }

    [Fact]
    public void InvestigationPerformanceEvidence_WhenNegativeRetryCountOrQueueAgeIsRecorded_RejectsIt()
    {
        var negativeRetryCount = Assert.Throws<ArgumentOutOfRangeException>(() =>
            InvestigationPerformanceEvidence.Create(new() { RetryCount = -1 }));
        var negativeQueueAge = Assert.Throws<ArgumentOutOfRangeException>(() =>
            InvestigationPerformanceEvidence.Create(new() { QueueAge = TimeSpan.FromMilliseconds(-1) }));

        Assert.Equal("retryCount", negativeRetryCount.ParamName);
        Assert.Equal("queueAge", negativeQueueAge.ParamName);
    }

    [Fact]
    public void TryGetQueueAge_WhenTheInitialQueuedEventWasNotPersisted_ReturnsUnavailable()
    {
        var investigation = Investigation.CreateQueued(
            Guid.Parse("6e8bce82-bec5-432f-b9e6-ddb0f84d6b3c"),
            "fixture",
            "outcome-no-data");
        investigation.StartAcquiring(new FixedTimeProvider(
            new DateTimeOffset(2026, 11, 17, 9, 0, 0, TimeSpan.Zero)));

        Assert.Null(investigation.TryGetQueueAge());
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
    public void CompleteSucceeded_WhenResultSourceDoesNotMatchInvestigation_RejectsIt()
    {
        var acquiringTimestamp = new DateTimeOffset(2026, 11, 16, 15, 0, 0, TimeSpan.Zero);
        var investigation = Investigation.CreateQueued(
            Guid.Parse("f116ecf4-1f8b-48b6-97aa-8b0d2a0856d4"),
            "fixture",
            "outcome-success-s1");
        var liveResult = InvestigationResult.CreateLive(
            resultId: $"cdse-preview-{new string('a', 64)}",
            sourceIdentifier: "S1A_IW_GRDH_1SDV_20240917T054321",
            acquiredAtUtc: new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero),
            previewReference: $"preview://v1/{new string('b', 64)}.png");
        investigation.StartAcquiring(new FixedTimeProvider(acquiringTimestamp));
        investigation.StartProcessing(new FixedTimeProvider(acquiringTimestamp.AddSeconds(1)));

        var exception = Assert.Throws<InvalidOperationException>(() => investigation.CompleteSucceeded(
            new FixedTimeProvider(acquiringTimestamp.AddSeconds(2)),
            liveResult));

        Assert.Contains("source mode", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(InvestigationState.Processing, investigation.State);
        Assert.Null(investigation.Result);
        Assert.Equal(Guid.Empty, liveResult.InvestigationId);
    }

    [Fact]
    public void InvestigationResult_WhenLiveAndMarkerSetIsAbsent_CreatesSourceSpecificResult()
    {
        var result = InvestigationResult.CreateLive(
            resultId: $"cdse-preview-{new string('a', 64)}",
            sourceIdentifier: "S1A_IW_GRDH_1SDV_20240917T054321",
            acquiredAtUtc: new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero),
            previewReference: $"preview://v1/{new string('b', 64)}.png");

        Assert.Equal("live", result.SourceMode);
        Assert.Equal(InvestigationResult.SafeLiveProcessingSummary, result.ProcessingSummary);
        Assert.Null(result.MarkerSetId);
    }

    [Theory]
    [InlineData("cdse-preview-short")]
    [InlineData("cdse-preview-AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    [InlineData("file://preview/aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public void InvestigationResult_WhenLiveResultIdentifierIsNotOpaque_RejectsIt(string resultId)
    {
        var exception = Assert.Throws<ArgumentException>(() => InvestigationResult.CreateLive(
            resultId,
            sourceIdentifier: "S1A_IW_GRDH_1SDV_20240917T054321",
            acquiredAtUtc: new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero),
            previewReference: $"preview://v1/{new string('b', 64)}.png"));

        Assert.Equal("resultId", exception.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("S1A/unsafe")]
    [InlineData("S1A unsafe")]
    public void InvestigationResult_WhenLiveSourceIdentifierIsUnsafe_RejectsIt(string sourceIdentifier)
    {
        var exception = Assert.Throws<ArgumentException>(() => InvestigationResult.CreateLive(
            resultId: $"cdse-preview-{new string('a', 64)}",
            sourceIdentifier,
            acquiredAtUtc: new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero),
            previewReference: $"preview://v1/{new string('b', 64)}.png"));

        Assert.Equal("sourceIdentifier", exception.ParamName);
    }

    [Fact]
    public void InvestigationResult_WhenLiveSourceIdentifierExceedsLimit_RejectsIt()
    {
        var exception = Assert.Throws<ArgumentException>(() => InvestigationResult.CreateLive(
            resultId: $"cdse-preview-{new string('a', 64)}",
            sourceIdentifier: new string('a', 257),
            acquiredAtUtc: new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero),
            previewReference: $"preview://v1/{new string('b', 64)}.png"));

        Assert.Equal("sourceIdentifier", exception.ParamName);
    }

    [Theory]
    [InlineData("preview://v1/short.png")]
    [InlineData("preview://v1/BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB.png")]
    [InlineData("/tmp/aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa.png")]
    public void InvestigationResult_WhenLivePreviewReferenceIsNotOpaque_RejectsIt(string previewReference)
    {
        var exception = Assert.Throws<ArgumentException>(() => InvestigationResult.CreateLive(
            resultId: $"cdse-preview-{new string('a', 64)}",
            sourceIdentifier: "S1A_IW_GRDH_1SDV_20240917T054321",
            acquiredAtUtc: new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero),
            previewReference));

        Assert.Equal("previewReference", exception.ParamName);
    }

    [Fact]
    public void InvestigationResult_WhenLiveAcquisitionTimeIsNotUtc_RejectsIt()
    {
        var exception = Assert.Throws<ArgumentException>(() => InvestigationResult.CreateLive(
            resultId: $"cdse-preview-{new string('a', 64)}",
            sourceIdentifier: "S1A_IW_GRDH_1SDV_20240917T054321",
            acquiredAtUtc: new DateTimeOffset(2024, 9, 17, 7, 43, 21, TimeSpan.FromHours(2)),
            previewReference: $"preview://v1/{new string('b', 64)}.png"));

        Assert.Equal("acquiredAtUtc", exception.ParamName);
    }

    [Theory]
    [InlineData("fixture", null, "markerSetId")]
    [InlineData("fixture", "", "markerSetId")]
    [InlineData("live", "markers-fixture-s1-success", "sourceMode")]
    [InlineData("live", "", "sourceMode")]
    [InlineData("unknown", null, "sourceMode")]
    [InlineData("Live", null, "sourceMode")]
    public void InvestigationResult_WhenSourceAndMarkerShapeIsMixedOrUnknown_RejectsIt(
        string sourceMode,
        string? markerSetId,
        string expectedParameter)
    {
        var exception = Assert.Throws<ArgumentException>(() => InvestigationResult.Create(
            resultId: "result-001",
            sourceMode,
            sourceIdentifier: "source-001",
            acquiredAtUtc: new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero),
            previewReference: "preview-reference-001",
            processingSummary: "Safe processing summary.",
            markerSetId));

        Assert.Equal(expectedParameter, exception.ParamName);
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

    [Fact]
    public void ScheduleRetry_WhenAcquiring_RecordsTheSafeFailureAndWaitsUntilTheConfiguredDueTime()
    {
        var queuedAtUtc = new DateTimeOffset(2026, 11, 17, 9, 0, 0, TimeSpan.Zero);
        var acquiringAtUtc = queuedAtUtc.AddSeconds(1);
        var retryAtUtc = acquiringAtUtc.AddSeconds(30);
        var investigation = Investigation.CreateQueued(
            Guid.Parse("d3b8f24f-6fb2-4d59-8978-e4d09a0d51eb"),
            Guid.Parse("7d73f6bc-c2a6-4cac-9a8c-f09ca7c2ea0f"),
            "live",
            fixtureOutcome: null,
            new FixedTimeProvider(queuedAtUtc));
        investigation.StartAcquiring(new FixedTimeProvider(acquiringAtUtc));

        investigation.ScheduleRetry(
            new FixedTimeProvider(acquiringAtUtc),
            failureCategory: "timeout",
            safeMessageCode: "source_request_timed_out",
            retryDelay: TimeSpan.FromSeconds(30));

        Assert.Equal(InvestigationState.Queued, investigation.State);
        Assert.Equal(1, investigation.RetryCount);
        Assert.Equal(retryAtUtc, investigation.NextAttemptAtUtc);
        Assert.Equal(acquiringAtUtc, investigation.AcquiringAtUtc);
        Assert.Equal("timeout", investigation.FailureCategory);
        Assert.Equal("source_request_timed_out", investigation.SafeMessageCode);
        Assert.Null(investigation.TerminalAtUtc);
        Assert.Throws<InvalidOperationException>(() =>
            investigation.StartAcquiring(new FixedTimeProvider(retryAtUtc.AddTicks(-1))));

        investigation.StartAcquiring(new FixedTimeProvider(retryAtUtc));

        Assert.Equal(InvestigationState.Acquiring, investigation.State);
        Assert.Equal(1, investigation.RetryCount);
        Assert.Equal(acquiringAtUtc, investigation.AcquiringAtUtc);
        Assert.Null(investigation.NextAttemptAtUtc);
        Assert.Null(investigation.FailureCategory);
        Assert.Null(investigation.SafeMessageCode);
        Assert.Collection(
            investigation.Events,
            queued => Assert.Equal(InvestigationState.Queued, queued.State),
            acquiring => Assert.Equal(InvestigationState.Acquiring, acquiring.State),
            retryScheduled =>
            {
                Assert.Equal(InvestigationState.Queued, retryScheduled.State);
                Assert.Equal("timeout", retryScheduled.FailureCategory);
                Assert.Equal("source_request_timed_out", retryScheduled.SafeMessageCode);
            },
            retryClaimed => Assert.Equal(InvestigationState.Acquiring, retryClaimed.State));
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
