using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Investigations;
using DarkVessels.Domain.Offers;
using DarkVessels.Infrastructure.IntegrationTests;
using DarkVessels.Infrastructure.Operations;
using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Infrastructure.Providers;
using DarkVessels.Infrastructure.Workers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using NetTopologySuite.Geometries;

namespace DarkVessels.Infrastructure.IntegrationTests.Workers;

[Collection("PostGIS")]
public sealed class ConfirmedLiveOrderWorkerTransactionTests
{
    private static readonly Guid SelectionId = Guid.Parse("3617a2e9-c3da-4c09-9e5f-d26b29410846");
    private static readonly Guid PurchaseOrderId = Guid.Parse("46eb5708-2b93-4903-b4da-75535e3b0e49");
    private static readonly Guid InvestigationId = Guid.Parse("f9a042c7-d2f3-42ff-b3c6-3a89970e1e95");
    private static readonly DateTimeOffset AcquiredAtUtc =
        new(2024, 9, 17, 5, 43, 21, TimeSpan.Zero);

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task ProcessOneAsync_WhenOneConfirmedLiveOrderIsQueued_PersistsItsSuccessExactlyOnce()
    {
        var options = await CreateQueuedLiveOrderAsync();
        var provider = new RecordingDataProvider(CreateSucceededOutcome());
        var worker = CreateWorker(options, provider);

        var firstDelivery = await worker.ProcessOneAsync();
        var replayDelivery = await worker.ProcessOneAsync();

        await using var verificationDatabase = new DataSelectionDbContext(options);
        var order = await verificationDatabase.PurchaseOrders
            .AsNoTracking()
            .Include(item => item.Investigation)
            .ThenInclude(item => item.Result)
            .SingleAsync(item => item.Id == PurchaseOrderId);
        var events = await verificationDatabase.InvestigationEvents
            .AsNoTracking()
            .Where(item => item.InvestigationId == InvestigationId)
            .OrderBy(item => item.Sequence)
            .ToArrayAsync();

        Assert.True(firstDelivery);
        Assert.False(replayDelivery);
        Assert.Equal(1, provider.AcquisitionCalls);
        Assert.Equal(InvestigationState.Succeeded, order.Investigation.State);
        Assert.Equal(1, await verificationDatabase.InvestigationResults.CountAsync());
        Assert.Equal(
            [
                InvestigationState.Queued,
                InvestigationState.Acquiring,
                InvestigationState.Processing,
                InvestigationState.Succeeded
            ],
            events.Select(item => item.State));
        Assert.Equal("live", order.Investigation.SourceMode);
        Assert.Equal("live", order.Investigation.Result?.SourceMode);
        Assert.Null(order.Investigation.Result?.MarkerSetId);
        var request = Assert.IsType<ProviderAcquisitionRequest>(provider.AcquisitionRequest);
        Assert.Equal("s1-offer-001", request.Offer.OfferId);
        Assert.Equal(new DateOnly(2024, 9, 9), request.DateRange.Start);
        Assert.Equal(new DateOnly(2024, 10, 9), request.DateRange.End);
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task ProcessOneAsync_WhenTwoWorkersRace_OnlyTheClaimWinnerContactsTheProvider()
    {
        var options = await CreateQueuedLiveOrderAsync();
        var provider = new BlockingDataProvider(CreateSucceededOutcome());
        var firstWorker = CreateWorker(options, provider);
        var secondWorker = CreateWorker(options, provider);

        var firstDelivery = firstWorker.ProcessOneAsync();
        await provider.AcquisitionStarted.Task.WaitAsync(TimeSpan.FromSeconds(2));
        var secondDelivery = await secondWorker.ProcessOneAsync();
        provider.ReleaseAcquisition();
        var firstResult = await firstDelivery;

        await using var verificationDatabase = new DataSelectionDbContext(options);
        var investigation = await verificationDatabase.Investigations
            .AsNoTracking()
            .SingleAsync(item => item.Id == InvestigationId);

        Assert.True(firstResult);
        Assert.False(secondDelivery);
        Assert.Equal(1, provider.AcquisitionCalls);
        Assert.Equal(InvestigationState.Succeeded, investigation.State);
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task ProcessOneAsync_WhenProviderReturnsNoData_PersistsOneTerminalNoDataOutcome()
    {
        var options = await CreateQueuedLiveOrderAsync();
        var provider = new RecordingDataProvider(new ProviderAcquisitionNoData());
        var worker = CreateWorker(options, provider);

        var processed = await worker.ProcessOneAsync();

        await using var verificationDatabase = new DataSelectionDbContext(options);
        var investigation = await verificationDatabase.Investigations
            .AsNoTracking()
            .SingleAsync(item => item.Id == InvestigationId);

        Assert.True(processed);
        Assert.Equal(1, provider.AcquisitionCalls);
        Assert.Equal(InvestigationState.NoData, investigation.State);
        Assert.Equal("no_matching_renderable_result", investigation.SafeMessageCode);
        Assert.Equal(0, await verificationDatabase.InvestigationResults.CountAsync());
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task ProcessOneAsync_WhenProviderReturnsClosedFailure_PersistsOneSafeTerminalFailure()
    {
        var options = await CreateQueuedLiveOrderAsync();
        var provider = new RecordingDataProvider(
            new ProviderAcquisitionFailure(DiagnosticKind.RequestTimedOut));
        var worker = CreateWorker(options, provider);

        var processed = await worker.ProcessOneAsync();

        await using var verificationDatabase = new DataSelectionDbContext(options);
        var investigation = await verificationDatabase.Investigations
            .AsNoTracking()
            .SingleAsync(item => item.Id == InvestigationId);

        Assert.True(processed);
        Assert.Equal(1, provider.AcquisitionCalls);
        Assert.Equal(InvestigationState.Failed, investigation.State);
        Assert.Equal("timeout", investigation.FailureCategory);
        Assert.Equal("source_request_timed_out", investigation.SafeMessageCode);
        Assert.Equal(0, await verificationDatabase.InvestigationResults.CountAsync());
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task ProcessOneAsync_WhenTransientFailuresRemain_SchedulesOnlyDueRetriesThenFailsOnceExhausted()
    {
        var options = await CreateQueuedLiveOrderAsync();
        var clock = new MutableTimeProvider(new DateTimeOffset(2026, 11, 17, 9, 0, 0, TimeSpan.Zero));
        var provider = new SequenceDataProvider(
            new ProviderAcquisitionFailure(DiagnosticKind.RequestTimedOut),
            new ProviderAcquisitionFailure(DiagnosticKind.RateLimited),
            new ProviderAcquisitionFailure(DiagnosticKind.ProviderUnavailable));
        var worker = CreateWorker(
            options,
            provider,
            retryPolicy: new ProviderRetryPolicy(
                maximumRetries: 2,
                initialDelay: TimeSpan.FromSeconds(30)),
            timeProvider: clock);

        var firstAttempt = await worker.ProcessOneAsync();
        var earlyDelivery = await worker.ProcessOneAsync();
        clock.Advance(TimeSpan.FromSeconds(30));
        var secondAttempt = await worker.ProcessOneAsync();
        clock.Advance(TimeSpan.FromSeconds(60));
        var finalAttempt = await worker.ProcessOneAsync();
        var replayDelivery = await worker.ProcessOneAsync();

        await using var verificationDatabase = new DataSelectionDbContext(options);
        var investigation = await verificationDatabase.Investigations
            .AsNoTracking()
            .Include(item => item.PerformanceEvidence)
            .SingleAsync(item => item.Id == InvestigationId);
        var events = await verificationDatabase.InvestigationEvents
            .AsNoTracking()
            .Where(item => item.InvestigationId == InvestigationId)
            .OrderBy(item => item.Sequence)
            .ToArrayAsync();

        Assert.True(firstAttempt);
        Assert.False(earlyDelivery);
        Assert.True(secondAttempt);
        Assert.True(finalAttempt);
        Assert.False(replayDelivery);
        Assert.Equal(3, provider.AcquisitionCalls);
        Assert.Equal(InvestigationState.Failed, investigation.State);
        Assert.Equal(2, investigation.RetryCount);
        Assert.Null(investigation.NextAttemptAtUtc);
        Assert.Equal("provider_unavailable", investigation.FailureCategory);
        Assert.Equal("source_temporarily_unavailable", investigation.SafeMessageCode);
        Assert.Equal(2, investigation.PerformanceEvidence?.RetryCount);
        Assert.Equal(
            [
                InvestigationState.Queued,
                InvestigationState.Acquiring,
                InvestigationState.Queued,
                InvestigationState.Acquiring,
                InvestigationState.Queued,
                InvestigationState.Acquiring,
                InvestigationState.Failed
            ],
            events.Select(item => item.State));
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task ProcessOneAsync_WhenProviderThrowsAfterClaim_DoesNotReplayTheProvider()
    {
        var options = await CreateQueuedLiveOrderAsync();
        var provider = new ThrowingDataProvider();
        var worker = CreateWorker(options, provider);

        await Assert.ThrowsAsync<InvalidOperationException>(() => worker.ProcessOneAsync());
        var replayProcessed = await worker.ProcessOneAsync();

        await using var verificationDatabase = new DataSelectionDbContext(options);
        var investigation = await verificationDatabase.Investigations
            .AsNoTracking()
            .SingleAsync(item => item.Id == InvestigationId);

        Assert.False(replayProcessed);
        Assert.Equal(1, provider.AcquisitionCalls);
        Assert.Equal(InvestigationState.Acquiring, investigation.State);
        Assert.Null(investigation.TerminalAtUtc);
        Assert.Equal(0, await verificationDatabase.InvestigationResults.CountAsync());
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task ProcessOneAsync_WhenTerminalSaveFails_CompensatesTheOrphanedPreviewWithoutReplay()
    {
        var options = await CreateOptionsThatFailOnTerminalSaveAsync();
        var provider = new RecordingDataProvider(CreateSucceededOutcome());
        var previewStore = new RecordingPreviewStore();
        var worker = CreateWorker(options, provider, previewStore);

        await Assert.ThrowsAsync<InvalidOperationException>(() => worker.ProcessOneAsync());
        var replayProcessed = await worker.ProcessOneAsync();

        await using var verificationDatabase = new DataSelectionDbContext(options);
        var investigation = await verificationDatabase.Investigations
            .AsNoTracking()
            .SingleAsync(item => item.Id == InvestigationId);

        Assert.False(replayProcessed);
        Assert.Equal(1, provider.AcquisitionCalls);
        Assert.Equal([CreateSucceededOutcome().PreviewReference], previewStore.DeletedReferences);
        Assert.Equal(InvestigationState.Acquiring, investigation.State);
        Assert.Null(investigation.TerminalAtUtc);
        Assert.Equal(0, await verificationDatabase.InvestigationResults.CountAsync());
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task ProcessOneAsync_WhenPreviewCompensationFails_RethrowsTheTerminalPersistenceFault()
    {
        var options = await CreateOptionsThatFailOnTerminalSaveAsync();
        var provider = new RecordingDataProvider(CreateSucceededOutcome());
        var previewStore = new RecordingPreviewStore
        {
            DeleteException = new IOException("Controlled preview compensation fault.")
        };
        var worker = CreateWorker(options, provider, previewStore);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => worker.ProcessOneAsync());
        var replayProcessed = await worker.ProcessOneAsync();

        Assert.Equal("Controlled terminal persistence fault.", exception.Message);
        Assert.False(replayProcessed);
        Assert.Equal(1, provider.AcquisitionCalls);
        Assert.Equal([CreateSucceededOutcome().PreviewReference], previewStore.DeletedReferences);
    }

    private static ConfirmedLiveOrderWorkerTransaction CreateWorker(
        DbContextOptions<DataSelectionDbContext> options,
        IInvestigationDataProvider provider,
        IProviderPreviewStore? previewStore = null,
        ProviderRetryPolicy? retryPolicy = null,
        TimeProvider? timeProvider = null)
    {
        var effectiveTimeProvider = timeProvider ?? new FixedTimeProvider(
            new DateTimeOffset(2026, 11, 17, 9, 0, 0, TimeSpan.Zero));
        return new ConfirmedLiveOrderWorkerTransaction(
            options,
            new ProviderTerminalOutcomeProcessor(
                provider,
                new SafeOperationalDiagnosticRecorder(
                    FixtureSafeMessageCatalog.LoadEmbedded(),
                    NullLogger<SafeOperationalDiagnosticRecorder>.Instance),
                effectiveTimeProvider,
                CreateBounds(),
                retryPolicy),
            effectiveTimeProvider,
            previewStore ?? new RecordingPreviewStore(),
            NullLogger<ConfirmedLiveOrderWorkerTransaction>.Instance);
    }

    private static async Task<DbContextOptions<DataSelectionDbContext>> CreateOptionsThatFailOnTerminalSaveAsync()
    {
        var options = await CreateQueuedLiveOrderAsync();
        return new DbContextOptionsBuilder<DataSelectionDbContext>(options)
            .AddInterceptors(new ThrowOnSecondSaveChangesInterceptor())
            .Options;
    }

    private static async Task<DbContextOptions<DataSelectionDbContext>> CreateQueuedLiveOrderAsync()
    {
        var options = DataSelectionDbContextOptions.CreateForPostgres(
            PostGisTestProfile.GetRequiredConnectionString());
        var order = PurchaseOrder.Create(
            id: PurchaseOrderId,
            confirmation: new CheckoutConfirmation(
                ConfirmationId: Guid.Parse("c9e78588-f0f9-4c0b-9af9-6453ad7d382f"),
                SelectionId: SelectionId,
                SelectedOfferId: "s1-offer-001"),
            ownerUserId: "buyer-a",
            organisationId: "org-alpha",
            selectedOffer: CreateSelectedOffer(),
            investigationId: InvestigationId,
            correlationId: Guid.Parse("42ee8f61-47b8-4e2d-a7a7-6944d3f5c33c"),
            timeProvider: new FixedTimeProvider(new DateTimeOffset(2026, 11, 17, 8, 59, 0, TimeSpan.Zero)));

        await using var database = new DataSelectionDbContext(options);
        await database.Database.EnsureDeletedAsync();
        await database.Database.EnsureCreatedAsync();
        database.DataSelections.Add(new PersistedDataSelection
        {
            Id = SelectionId,
            OwnerUserId = "buyer-a",
            OrganisationId = "org-alpha",
            SourceMode = "live",
            StartDate = new DateOnly(2024, 9, 9),
            EndDate = new DateOnly(2024, 10, 9),
            RequestedCollections = ["sentinel-1"],
            AreaOfInterest = CreatePolygon()
        });
        database.PurchaseOrders.Add(order);
        await database.SaveChangesAsync();
        return options;
    }

    private static SelectedOfferSnapshot CreateSelectedOffer() => new(
        SourceMode: "live",
        OfferId: "s1-offer-001",
        Collection: "sentinel-1",
        AcquiredAtUtc,
        SourceIdentifier: "S1A_IW_GRDH_1SDV_20240917T054321",
        SpatialContext: new OfferSpatialContext(10, 56, 10.01, 56.01),
        SimulatedQuote: new SimulatedQuote(
            Currency: "DKK",
            Amount: 1250m,
            Label: "Simulated quote — no payment is taken"),
        FixtureOutcomeId: null);

    private static Polygon CreatePolygon() =>
        new GeometryFactory(new PrecisionModel(), srid: 4326).CreatePolygon(
        [
            new Coordinate(10, 56),
            new Coordinate(10.01, 56),
            new Coordinate(10.01, 56.01),
            new Coordinate(10, 56.01),
            new Coordinate(10, 56)
        ]);

    private static ProviderRequestBounds CreateBounds() => new(
        maximumOffersPerSelection: 1,
        offerSearchTimeout: TimeSpan.FromSeconds(20),
        acquisitionTimeout: TimeSpan.FromSeconds(90),
        maximumPreviewWidthPixels: 256,
        maximumPreviewHeightPixels: 256,
        maximumPreviewBytes: 2 * 1024 * 1024);

    private static ProviderAcquisitionSucceeded CreateSucceededOutcome() => new(
        $"cdse-preview-{new string('a', 64)}",
        "S1A_IW_GRDH_1SDV_20240917T054321",
        AcquiredAtUtc,
        $"preview://v1/{new string('b', 64)}.png",
        "image/png",
        1024,
        ProviderAcquisitionSucceeded.SafeSentinelOneProcessingSummary);

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private sealed class MutableTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        private DateTimeOffset _utcNow = utcNow;

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public void Advance(TimeSpan elapsed) => _utcNow = _utcNow.Add(elapsed);
    }

    private class RecordingDataProvider(ProviderAcquisitionOutcome outcome) : IInvestigationDataProvider
    {
        private int _acquisitionCalls;

        public int AcquisitionCalls => _acquisitionCalls;

        public ProviderAcquisitionRequest? AcquisitionRequest { get; private set; }

        public Task<ProviderOfferSearchOutcome> FindOffersAsync(
            ProviderOfferSearchRequest request,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public virtual Task<ProviderAcquisitionOutcome> AcquireAsync(
            ProviderAcquisitionRequest request,
            CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _acquisitionCalls);
            AcquisitionRequest = request;
            return Task.FromResult(outcome);
        }
    }

    private sealed class BlockingDataProvider(ProviderAcquisitionOutcome outcome) : RecordingDataProvider(outcome)
    {
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource AcquisitionStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override async Task<ProviderAcquisitionOutcome> AcquireAsync(
            ProviderAcquisitionRequest request,
            CancellationToken cancellationToken = default)
        {
            var acquisition = base.AcquireAsync(request, cancellationToken);
            AcquisitionStarted.TrySetResult();
            await _release.Task.WaitAsync(cancellationToken);
            return await acquisition;
        }

        public void ReleaseAcquisition() => _release.TrySetResult();
    }

    private sealed class ThrowingDataProvider : IInvestigationDataProvider
    {
        private int _acquisitionCalls;

        public int AcquisitionCalls => _acquisitionCalls;

        public Task<ProviderOfferSearchOutcome> FindOffersAsync(
            ProviderOfferSearchRequest request,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ProviderAcquisitionOutcome> AcquireAsync(
            ProviderAcquisitionRequest request,
            CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _acquisitionCalls);
            throw new InvalidOperationException("Controlled provider fault.");
        }
    }

    private sealed class SequenceDataProvider(
        params ProviderAcquisitionOutcome[] outcomes) : IInvestigationDataProvider
    {
        private readonly Queue<ProviderAcquisitionOutcome> _outcomes = new(outcomes);
        private int _acquisitionCalls;

        public int AcquisitionCalls => _acquisitionCalls;

        public Task<ProviderOfferSearchOutcome> FindOffersAsync(
            ProviderOfferSearchRequest request,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ProviderAcquisitionOutcome> AcquireAsync(
            ProviderAcquisitionRequest request,
            CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _acquisitionCalls);
            return Task.FromResult(_outcomes.Dequeue());
        }
    }

    private sealed class RecordingPreviewStore : IProviderPreviewStore
    {
        public List<string?> DeletedReferences { get; } = [];

        public Exception? DeleteException { get; init; }

        public Task<StoredProviderPreview?> StoreAsync(
            Stream content,
            ProviderPreviewStorageRequest request,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ProviderPreviewContent?> ReadAsync(
            string? previewReference,
            long maximumBytes,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<ProviderPreviewContent?>(null);

        public Task<bool> DeleteAsync(
            string? previewReference,
            CancellationToken cancellationToken = default)
        {
            DeletedReferences.Add(previewReference);
            if (DeleteException is not null)
            {
                throw DeleteException;
            }

            return Task.FromResult(true);
        }

        public Task<PreviewTemporaryFileCleanupResult> CleanupTemporaryFilesAsync(
            DateTimeOffset staleBeforeUtc,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new PreviewTemporaryFileCleanupResult(0, 0, 0));
    }

    private sealed class ThrowOnSecondSaveChangesInterceptor : SaveChangesInterceptor
    {
        private int _saveCount;

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (Interlocked.Increment(ref _saveCount) == 2)
            {
                throw new InvalidOperationException("Controlled terminal persistence fault.");
            }

            return ValueTask.FromResult(result);
        }
    }
}
