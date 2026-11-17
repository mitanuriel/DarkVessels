using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Investigations;
using DarkVessels.Domain.Offers;
using DarkVessels.Infrastructure.IntegrationTests;
using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Infrastructure.Providers;
using DarkVessels.Infrastructure.Workers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NetTopologySuite.Geometries;

namespace DarkVessels.Infrastructure.IntegrationTests.Workers;

[Collection("PostGIS")]
public sealed class PreviewTemporaryFileRetentionCycleTests
{
    private static readonly DateTimeOffset SweepAtUtc =
        new(2026, 11, 17, 12, 0, 0, TimeSpan.Zero);

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task RunOnceAsync_WhenTheStoreCleansStaleStagingFiles_PersistsASafeCompletedAuditWithoutChangingInvestigations()
    {
        var options = await CreateEmptyDatabaseAsync();
        var cycle = CreateCycle(
            options,
            new RecordingPreviewStore(new PreviewTemporaryFileCleanupResult(2, 2, 0)));

        var audit = await cycle.RunOnceAsync();

        Assert.Equal(SweepAtUtc, audit.RecordedAtUtc);
        Assert.Equal(SweepAtUtc.AddHours(-24), audit.StaleBeforeUtc);
        Assert.Equal(2, audit.EligibleFileCount);
        Assert.Equal(2, audit.DeletedFileCount);
        Assert.Equal(0, audit.FailedFileCount);
        Assert.Equal("completed", audit.OutcomeCode);
        await using var verificationDatabase = new DataSelectionDbContext(options);
        var persistedAudit = await verificationDatabase.PreviewTemporaryFileCleanupAudits.SingleAsync();
        Assert.Equal(audit.Id, persistedAudit.Id);
        Assert.Equal(audit.RecordedAtUtc, persistedAudit.RecordedAtUtc);
        Assert.Equal(audit.StaleBeforeUtc, persistedAudit.StaleBeforeUtc);
        Assert.Equal(audit.DeletedFileCount, persistedAudit.DeletedFileCount);
        Assert.Empty(await verificationDatabase.Investigations.ToListAsync());
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task RunOnceAsync_WhenCleanupThrowsASafeInfrastructureFault_PersistsAFailedAuditWithoutChangingInvestigations()
    {
        var options = await CreateEmptyDatabaseAsync();
        await SeedSucceededLiveOrderAsync(options);
        var cycle = CreateCycle(options, new ThrowingPreviewStore());

        var audit = await cycle.RunOnceAsync();

        Assert.Equal(0, audit.EligibleFileCount);
        Assert.Equal(0, audit.DeletedFileCount);
        Assert.Equal(1, audit.FailedFileCount);
        Assert.Equal("cleanup_failed", audit.OutcomeCode);
        await using var verificationDatabase = new DataSelectionDbContext(options);
        var persistedAudit = await verificationDatabase.PreviewTemporaryFileCleanupAudits.SingleAsync();
        Assert.Equal("cleanup_failed", persistedAudit.OutcomeCode);
        var successfulInvestigation = await verificationDatabase.Investigations
            .Include(investigation => investigation.Result)
            .SingleAsync();
        Assert.Equal(InvestigationState.Succeeded, successfulInvestigation.State);
        Assert.NotNull(successfulInvestigation.Result);
    }

    private static PreviewTemporaryFileRetentionCycle CreateCycle(
        DbContextOptions<DataSelectionDbContext> options,
        IProviderPreviewStore previewStore) =>
        new(
            options,
            previewStore,
            new PreviewTemporaryFileRetentionPolicy(
                temporaryFileMaximumAge: TimeSpan.FromHours(24),
                sweepInterval: TimeSpan.FromHours(1)),
            new FixedTimeProvider(SweepAtUtc),
            NullLogger<PreviewTemporaryFileRetentionCycle>.Instance);

    private static async Task<DbContextOptions<DataSelectionDbContext>> CreateEmptyDatabaseAsync()
    {
        var options = DataSelectionDbContextOptions.CreateForPostgres(
            PostGisTestProfile.GetRequiredConnectionString());
        await using var database = new DataSelectionDbContext(options);
        await database.Database.EnsureDeletedAsync();
        await database.Database.EnsureCreatedAsync();
        return options;
    }

    private static async Task SeedSucceededLiveOrderAsync(
        DbContextOptions<DataSelectionDbContext> options)
    {
        var selectionId = Guid.Parse("8f1f0aad-2d26-4db7-a303-728e868a5a2b");
        var order = PurchaseOrder.Create(
            id: Guid.Parse("64c2eecc-28c0-4d0b-babc-1e02b1d004b9"),
            confirmation: new CheckoutConfirmation(
                Guid.Parse("e71ad597-6f38-4ecf-9364-149e640be7ca"),
                selectionId,
                "s1-offer-001"),
            ownerUserId: "buyer-a",
            organisationId: "org-alpha",
            selectedOffer: new SelectedOfferSnapshot(
                SourceMode: "live",
                OfferId: "s1-offer-001",
                Collection: "sentinel-1",
                AcquiredAtUtc: new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero),
                SourceIdentifier: "S1A_IW_GRDH_1SDV_20240917T054321",
                SpatialContext: new OfferSpatialContext(10, 56, 10.01, 56.01),
                SimulatedQuote: new SimulatedQuote(
                    "DKK",
                    1250m,
                    "Simulated quote — no payment is taken"),
                FixtureOutcomeId: null),
            investigationId: Guid.Parse("f06173d1-48ae-4feb-81df-5f8f844687cd"),
            correlationId: Guid.Parse("5bd75fc2-7dfc-47e9-b38e-4812a4c4b026"),
            timeProvider: new FixedTimeProvider(SweepAtUtc.AddMinutes(-3)));
        order.Investigation.StartAcquiring(new FixedTimeProvider(SweepAtUtc.AddMinutes(-2)));
        order.Investigation.StartProcessing(new FixedTimeProvider(SweepAtUtc.AddMinutes(-1)));
        order.Investigation.CompleteSucceeded(
            new FixedTimeProvider(SweepAtUtc),
            InvestigationResult.CreateLive(
                $"cdse-preview-{new string('a', 64)}",
                "S1A_IW_GRDH_1SDV_20240917T054321",
                new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero),
                $"preview://v1/{new string('b', 64)}.png"));

        await using var database = new DataSelectionDbContext(options);
        database.DataSelections.Add(new PersistedDataSelection
        {
            Id = selectionId,
            OwnerUserId = "buyer-a",
            OrganisationId = "org-alpha",
            SourceMode = "live",
            StartDate = new DateOnly(2024, 9, 9),
            EndDate = new DateOnly(2024, 10, 9),
            RequestedCollections = ["sentinel-1"],
            AreaOfInterest = new GeometryFactory(new PrecisionModel(), srid: 4326).CreatePolygon(
            [
                new Coordinate(10, 56),
                new Coordinate(10.01, 56),
                new Coordinate(10.01, 56.01),
                new Coordinate(10, 56.01),
                new Coordinate(10, 56)
            ])
        });
        database.PurchaseOrders.Add(order);
        await database.SaveChangesAsync();
    }

    private sealed class RecordingPreviewStore(
        PreviewTemporaryFileCleanupResult cleanup) : IProviderPreviewStore
    {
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
            CancellationToken cancellationToken = default) => Task.FromResult(false);

        public Task<PreviewTemporaryFileCleanupResult> CleanupTemporaryFilesAsync(
            DateTimeOffset staleBeforeUtc,
            CancellationToken cancellationToken = default) => Task.FromResult(cleanup);
    }

    private sealed class ThrowingPreviewStore : IProviderPreviewStore
    {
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
            CancellationToken cancellationToken = default) => Task.FromResult(false);

        public Task<PreviewTemporaryFileCleanupResult> CleanupTemporaryFilesAsync(
            DateTimeOffset staleBeforeUtc,
            CancellationToken cancellationToken = default) =>
            throw new IOException("Controlled cleanup failure.");
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
