using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Investigations;
using DarkVessels.Domain.Offers;
using DarkVessels.Infrastructure.Operations;
using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Web.IntegrationTests.Selections;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NetTopologySuite.Geometries;

namespace DarkVessels.Web.IntegrationTests.Checkout;

public sealed class PostGisCheckoutWebFactory : PostGisSelectionWebFactory
{
    private const string RedactionSentinel = "TEST_SECRET_SENTINEL_6F2B";
    public static readonly Guid CheckoutSelectionId = Guid.Parse("b0c826ca-46f1-4f38-8efd-9c89cdb1d125");
    public static readonly Guid NoOfferSelectionId = Guid.Parse("ad78907f-7b15-4bbd-8272-4e7b7596417b");
    public static readonly Guid CompletedResultOrderId = Guid.Parse("e21c8db6-2d8c-4f99-b1f0-c1a468941e82");
    public static readonly Guid LiveResultOrderId = Guid.Parse("caee5a36-a91e-45ea-9377-5c0c4d0f9450");
    public static readonly Guid FailedOrderId = Guid.Parse("261b049d-e1ac-4ed8-9417-91ccca04fddd");
    public static readonly Guid CompletedResultCorrelationId = Guid.Parse("b2b9d048-aa11-4ee0-b979-da3e3586c710");
    public static readonly Guid FailedOrderCorrelationId = Guid.Parse("b63c58ee-0f41-4a7d-8e27-5ebddad9d4bf");

    public async Task ResetCheckoutSelectionsAsync()
    {
        var options = DataSelectionDbContextOptions.CreateForPostgres(
            WebPostGisTestProfile.GetRequiredConnectionString());

        await using var database = new DataSelectionDbContext(options);
        await database.Database.EnsureCreatedAsync();
        await database.OperationalReviews.ExecuteDeleteAsync();
        await database.InvestigationEvents.ExecuteDeleteAsync();
        await database.Investigations.ExecuteDeleteAsync();
        await database.PurchaseOrders.ExecuteDeleteAsync();
        await database.DataSelections.ExecuteDeleteAsync();
        database.DataSelections.AddRange(
            CreateSelection(
                CheckoutSelectionId,
                [
                    new Coordinate(10.0000, 56.0000),
                    new Coordinate(10.0100, 56.0000),
                    new Coordinate(10.0100, 56.0100),
                    new Coordinate(10.0000, 56.0100),
                    new Coordinate(10.0000, 56.0000)
                ]),
            CreateSelection(
                NoOfferSelectionId,
                [
                    new Coordinate(10.0400, 56.0000),
                    new Coordinate(10.0500, 56.0000),
                    new Coordinate(10.0500, 56.0100),
                    new Coordinate(10.0400, 56.0100),
                    new Coordinate(10.0400, 56.0000)
                ]));
        await database.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<PurchaseOrder>> GetPurchaseOrdersAsync()
    {
        var options = DataSelectionDbContextOptions.CreateForPostgres(
            WebPostGisTestProfile.GetRequiredConnectionString());

        await using var database = new DataSelectionDbContext(options);
        return await database.PurchaseOrders
            .AsNoTracking()
            .Include(order => order.Investigation)
            .ThenInclude(investigation => investigation.Result)
            .OrderBy(order => order.Id)
            .ToListAsync();
    }

    public async Task<PersistedRecordCounts> GetPersistedRecordCountsAsync()
    {
        var options = DataSelectionDbContextOptions.CreateForPostgres(
            WebPostGisTestProfile.GetRequiredConnectionString());

        await using var database = new DataSelectionDbContext(options);
        return new PersistedRecordCounts(
            await database.DataSelections.CountAsync(),
            await database.PurchaseOrders.CountAsync(),
            await database.Investigations.CountAsync(),
            await database.InvestigationResults.CountAsync());
    }

    public static async Task ResetCompletedResultAsync()
    {
        var options = DataSelectionDbContextOptions.CreateForPostgres(
            WebPostGisTestProfile.GetRequiredConnectionString());

        await using var database = new DataSelectionDbContext(options);
        await database.Database.EnsureCreatedAsync();
        await database.OperationalReviews.ExecuteDeleteAsync();
        await database.InvestigationResults.ExecuteDeleteAsync();
        await database.InvestigationEvents.ExecuteDeleteAsync();
        await database.Investigations.ExecuteDeleteAsync();
        await database.PurchaseOrders.ExecuteDeleteAsync();
        await database.DataSelections.ExecuteDeleteAsync();
        database.DataSelections.Add(CreateSelection(
            CheckoutSelectionId,
            [
                new Coordinate(10.0000, 56.0000),
                new Coordinate(10.0100, 56.0000),
                new Coordinate(10.0100, 56.0100),
                new Coordinate(10.0000, 56.0100),
                new Coordinate(10.0000, 56.0000)
            ]));
        database.PurchaseOrders.Add(CreateSucceededOrder());
        await database.SaveChangesAsync();
    }

    public static async Task ResetFailedOrderAsync()
    {
        var options = DataSelectionDbContextOptions.CreateForPostgres(
            WebPostGisTestProfile.GetRequiredConnectionString());

        await using var database = new DataSelectionDbContext(options);
        await database.Database.EnsureCreatedAsync();
        await database.OperationalReviews.ExecuteDeleteAsync();
        await database.InvestigationResults.ExecuteDeleteAsync();
        await database.InvestigationEvents.ExecuteDeleteAsync();
        await database.Investigations.ExecuteDeleteAsync();
        await database.PurchaseOrders.ExecuteDeleteAsync();
        await database.DataSelections.ExecuteDeleteAsync();
        database.DataSelections.Add(CreateSelection(
            CheckoutSelectionId,
            [
                new Coordinate(10.0000, 56.0000),
                new Coordinate(10.0100, 56.0000),
                new Coordinate(10.0100, 56.0100),
                new Coordinate(10.0000, 56.0100),
                new Coordinate(10.0000, 56.0000)
            ]));
        database.PurchaseOrders.Add(CreateFailedOrder());
        await database.SaveChangesAsync();
    }

    public static async Task ResetLiveResultAsync()
    {
        var options = DataSelectionDbContextOptions.CreateForPostgres(
            WebPostGisTestProfile.GetRequiredConnectionString());

        await using var database = new DataSelectionDbContext(options);
        await database.Database.EnsureCreatedAsync();
        await database.OperationalReviews.ExecuteDeleteAsync();
        await database.InvestigationResults.ExecuteDeleteAsync();
        await database.InvestigationEvents.ExecuteDeleteAsync();
        await database.Investigations.ExecuteDeleteAsync();
        await database.PurchaseOrders.ExecuteDeleteAsync();
        await database.DataSelections.ExecuteDeleteAsync();
        database.DataSelections.Add(CreateSelection(
            CheckoutSelectionId,
            [
                new Coordinate(10.0000, 56.0000),
                new Coordinate(10.0100, 56.0000),
                new Coordinate(10.0100, 56.0100),
                new Coordinate(10.0000, 56.0100),
                new Coordinate(10.0000, 56.0000)
            ],
            sourceMode: "live"));
        database.PurchaseOrders.Add(CreateSucceededLiveOrder());
        await database.SaveChangesAsync();
    }

    private static PersistedDataSelection CreateSelection(
        Guid id,
        Coordinate[] coordinates,
        string sourceMode = "fixture") => new()
        {
            Id = id,
            OwnerUserId = "buyer-a",
            OrganisationId = "org-alpha",
            SourceMode = sourceMode,
            StartDate = new DateOnly(2024, 9, 9),
            EndDate = new DateOnly(2024, 10, 9),
            RequestedCollections = ["sentinel-1"],
            AreaOfInterest = new GeometryFactory(new PrecisionModel(), srid: 4326)
                .CreatePolygon(coordinates)
        };

    private static PurchaseOrder CreateSucceededOrder()
    {
        var order = PurchaseOrder.Create(
            id: CompletedResultOrderId,
            confirmation: new CheckoutConfirmation(
                ConfirmationId: Guid.Parse("1bbf0516-5fd5-4c72-b756-b1399c8603e7"),
                SelectionId: CheckoutSelectionId,
                SelectedOfferId: "offer-fixture-s2-result-review"),
            ownerUserId: "buyer-a",
            organisationId: "org-alpha",
            selectedOffer: new SelectedOfferSnapshot(
                SourceMode: "fixture",
                OfferId: "offer-fixture-s2-result-review",
                Collection: "sentinel-2",
                AcquiredAtUtc: new DateTimeOffset(2024, 9, 19, 10, 15, 0, TimeSpan.Zero),
                SourceIdentifier: "fixture-s2-result-review",
                SpatialContext: new OfferSpatialContext(10.00, 56.00, 10.01, 56.01),
                SimulatedQuote: new SimulatedQuote(
                    Currency: "DKK",
                    Amount: 1100m,
                    Label: "Simulated quote — no payment is taken"),
                FixtureOutcomeId: "outcome-success-s1"),
                investigationId: Guid.Parse("6b1f2ecf-fb8b-471e-8764-7a2783bb3f7d"),
                correlationId: CompletedResultCorrelationId,
                timeProvider: new FixedTimeProvider(new DateTimeOffset(2026, 11, 11, 14, 59, 0, TimeSpan.Zero)));
        var acquiringAtUtc = new DateTimeOffset(2026, 11, 11, 15, 0, 0, TimeSpan.Zero);
        order.Investigation.StartAcquiring(new FixedTimeProvider(acquiringAtUtc));
        order.Investigation.StartProcessing(new FixedTimeProvider(acquiringAtUtc.AddSeconds(1)));
        order.Investigation.CompleteSucceeded(
            new FixedTimeProvider(acquiringAtUtc.AddSeconds(3)),
            InvestigationResult.Create(
                resultId: "fixture-result-s1-success",
                sourceMode: "fixture",
                sourceIdentifier: "fixture-s2-result-review",
                acquiredAtUtc: new DateTimeOffset(2024, 9, 19, 10, 15, 0, TimeSpan.Zero),
                previewReference: "fixture://v1/previews/fixture-s1-demo.svg",
                processingSummary: "Simulated fixture processing; no vessel-detection model was run.",
                markerSetId: "markers-fixture-s1-success"));
        order.Investigation.RecordPerformanceEvidence(InvestigationPerformanceEvidence.Create());
        return order;
    }

    private static PurchaseOrder CreateFailedOrder()
    {
        var order = PurchaseOrder.Create(
            id: FailedOrderId,
            confirmation: new CheckoutConfirmation(
                ConfirmationId: Guid.Parse("10d4154c-1bcc-47cf-908f-25fead7d8eaa"),
                SelectionId: CheckoutSelectionId,
                SelectedOfferId: "offer-fixture-s1-failure-timeout"),
            ownerUserId: "buyer-a",
            organisationId: "org-alpha",
            selectedOffer: new SelectedOfferSnapshot(
                SourceMode: "fixture",
                OfferId: "offer-fixture-s1-failure-timeout",
                Collection: "sentinel-1",
                AcquiredAtUtc: new DateTimeOffset(2024, 9, 22, 5, 43, 21, TimeSpan.Zero),
                SourceIdentifier: "fixture-s1-failure-timeout",
                SpatialContext: new OfferSpatialContext(10.00, 56.00, 10.01, 56.01),
                SimulatedQuote: new SimulatedQuote(
                    Currency: "DKK",
                    Amount: 1200m,
                    Label: "Simulated quote — no payment is taken"),
                FixtureOutcomeId: "failure-timeout"),
                investigationId: Guid.Parse("b509e2a0-e5c1-40b8-a00f-a5783c40a7c5"),
                correlationId: FailedOrderCorrelationId,
                timeProvider: new FixedTimeProvider(new DateTimeOffset(2026, 11, 11, 17, 14, 0, TimeSpan.Zero)));
        var acquiringAtUtc = new DateTimeOffset(2026, 11, 11, 17, 15, 0, TimeSpan.Zero);
        order.Investigation.StartAcquiring(new FixedTimeProvider(acquiringAtUtc));
        new SafeOperationalDiagnosticRecorder(
            FixtureSafeMessageCatalog.LoadEmbedded(),
            NullLogger<SafeOperationalDiagnosticRecorder>.Instance)
            .RecordFailure(
                order.Investigation,
            new FixedTimeProvider(acquiringAtUtc.AddSeconds(3)),
            new RawDiagnosticInput(
                DiagnosticKind.RequestTimedOut,
                $"Authorization: Bearer {RedactionSentinel}; response body: {RedactionSentinel}",
                $"Copernicus__ClientSecret={RedactionSentinel}; ConnectionStrings__DarkVessels=Host=localhost;Password={RedactionSentinel}"));
        return order;
    }

    private static PurchaseOrder CreateSucceededLiveOrder()
    {
        var order = PurchaseOrder.Create(
            id: LiveResultOrderId,
            confirmation: new CheckoutConfirmation(
                ConfirmationId: Guid.Parse("9715f956-c3d7-4fc5-a486-74cee62a6e0f"),
                SelectionId: CheckoutSelectionId,
                SelectedOfferId: "offer-live-s1-result-review"),
            ownerUserId: "buyer-a",
            organisationId: "org-alpha",
            selectedOffer: new SelectedOfferSnapshot(
                SourceMode: "live",
                OfferId: "offer-live-s1-result-review",
                Collection: "sentinel-1",
                AcquiredAtUtc: new DateTimeOffset(2024, 9, 19, 10, 15, 0, TimeSpan.Zero),
                SourceIdentifier: "S1A_IW_GRDH_1SDV_20240919T101500_20240919T101525_055555_06ABCDE_1234",
                SpatialContext: new OfferSpatialContext(10.00, 56.00, 10.01, 56.01),
                SimulatedQuote: new SimulatedQuote(
                    Currency: "DKK",
                    Amount: 1100m,
                    Label: "Simulated quote — no payment is taken"),
                FixtureOutcomeId: null),
            investigationId: Guid.Parse("7b9003d2-628b-4825-a1b7-a46613f5b36c"),
            correlationId: Guid.Parse("e315b73a-a23e-429c-8c51-6d2e7cb52a41"),
            timeProvider: new FixedTimeProvider(new DateTimeOffset(2026, 11, 11, 14, 59, 0, TimeSpan.Zero)));
        var acquiringAtUtc = new DateTimeOffset(2026, 11, 11, 15, 0, 0, TimeSpan.Zero);
        order.Investigation.StartAcquiring(new FixedTimeProvider(acquiringAtUtc));
        order.Investigation.StartProcessing(new FixedTimeProvider(acquiringAtUtc.AddSeconds(1)));
        order.Investigation.CompleteSucceeded(
            new FixedTimeProvider(acquiringAtUtc.AddSeconds(3)),
            InvestigationResult.CreateLive(
                resultId: $"cdse-preview-{new string('a', 64)}",
                sourceIdentifier: "S1A_IW_GRDH_1SDV_20240919T101500_20240919T101525_055555_06ABCDE_1234",
                acquiredAtUtc: new DateTimeOffset(2024, 9, 19, 10, 15, 0, TimeSpan.Zero),
                previewReference: $"preview://v1/{new string('b', 64)}.png"));
        order.Investigation.RecordPerformanceEvidence(InvestigationPerformanceEvidence.Create(new()
        {
            AcquisitionDuration = TimeSpan.FromMilliseconds(842),
            TotalJobDuration = TimeSpan.FromSeconds(3),
            QueueAge = TimeSpan.FromMinutes(1),
            RetryCount = 0,
            TransferredOrProducedByteCount = 28668,
            MaximumPreviewWidthPixels = 256,
            MaximumPreviewHeightPixels = 256,
            MaximumPreviewBytes = 2 * 1024 * 1024,
            AcquisitionTimeout = TimeSpan.FromSeconds(90)
        }));
        return order;
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}

public sealed record PersistedRecordCounts(
    int Selections,
    int Orders,
    int Investigations,
    int Results);
