using System.Text.Json;
using DarkVessels.Domain.Access;
using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Investigations;
using DarkVessels.Domain.Offers;
using DarkVessels.Infrastructure.Operations;
using DarkVessels.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NetTopologySuite.Geometries;

namespace DarkVessels.Infrastructure.IntegrationTests.Operations;

[Collection("PostGIS")]
public sealed class OperationalRecordReadServiceTests
{
    private const string RedactionSentinel = "TEST_SECRET_SENTINEL_6F2B";
    private static readonly Guid CorrelationId = Guid.Parse("84a4d8ac-0cec-4df3-97c8-7dc8eab01876");
    private static readonly Guid InvestigationId = Guid.Parse("b37a42ba-e031-43cd-a69e-4506c292b2b7");
    private static readonly Guid OrderId = Guid.Parse("b7cc0212-55c3-45a5-ae4d-9e90f32e2459");
    private static readonly Guid SelectionId = Guid.Parse("be3621c3-bff5-408e-bf68-a36d32a73f35");

    [Fact]
    public async Task FindForOperatorAsync_WhenCorrelationIdIsEmpty_RejectsTheRequestBeforeOpeningTheDatabase()
    {
        var service = new OperationalRecordReadService(
            new DbContextOptions<DataSelectionDbContext>(),
            FixtureSafeMessageCatalog.LoadEmbedded());

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.FindForOperatorAsync(
            Guid.Empty,
            new RequestingUser("operator-a", "platform", PlatformRole.PlatformOperator)));
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task FindForOperatorAsync_WhenOperatorReadsKnownCorrelation_ReturnsOnlyOrderedSafeLifecycleEvidence()
    {
        var service = await CreateSeededServiceAsync();

        var record = await service.FindForOperatorAsync(
            CorrelationId,
            new RequestingUser("operator-a", "platform", PlatformRole.PlatformOperator));

        var safeRecord = Assert.IsType<OperationalRecordView>(record);
        Assert.Equal(CorrelationId, safeRecord.CorrelationId);
        Assert.Collection(
            safeRecord.Events,
            queued =>
            {
                Assert.Equal(new DateTimeOffset(2026, 11, 11, 18, 0, 0, TimeSpan.Zero), queued.OccurredAtUtc);
                Assert.Equal(InvestigationState.Queued, queued.State);
                Assert.Equal("fixture", queued.SourceMode);
                Assert.Null(queued.FailureCategory);
                Assert.Null(queued.SafeMessageCode);
            },
            acquiring =>
            {
                Assert.Equal(new DateTimeOffset(2026, 11, 11, 18, 0, 1, TimeSpan.Zero), acquiring.OccurredAtUtc);
                Assert.Equal(InvestigationState.Acquiring, acquiring.State);
            },
            processing =>
            {
                Assert.Equal(new DateTimeOffset(2026, 11, 11, 18, 0, 2, TimeSpan.Zero), processing.OccurredAtUtc);
                Assert.Equal(InvestigationState.Processing, processing.State);
            },
            failed =>
            {
                Assert.Equal(new DateTimeOffset(2026, 11, 11, 18, 0, 3, TimeSpan.Zero), failed.OccurredAtUtc);
                Assert.Equal(InvestigationState.Failed, failed.State);
                Assert.Equal("fixture", failed.SourceMode);
                Assert.Equal("timeout", failed.FailureCategory);
                Assert.Equal("source_request_timed_out", failed.SafeMessageCode);
                Assert.Equal("The source request timed out.", failed.SafeMessageText);
            });

        Assert.Equal(
            ["CorrelationId", "Events"],
            typeof(OperationalRecordView).GetProperties().Select(property => property.Name).Order());
        Assert.Equal(
            ["FailureCategory", "OccurredAtUtc", "SafeMessageCode", "SafeMessageText", "SourceMode", "State"],
            typeof(OperationalEventView).GetProperties().Select(property => property.Name).Order());

        var serializedRecord = JsonSerializer.Serialize(safeRecord);
        Assert.DoesNotContain(OrderId.ToString(), serializedRecord, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(InvestigationId.ToString(), serializedRecord, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(SelectionId.ToString(), serializedRecord, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("buyer-sensitive", serializedRecord, StringComparison.Ordinal);
        Assert.DoesNotContain("org-sensitive", serializedRecord, StringComparison.Ordinal);
        Assert.DoesNotContain("offer-sensitive", serializedRecord, StringComparison.Ordinal);
        Assert.DoesNotContain("fixture-outcome-sensitive", serializedRecord, StringComparison.Ordinal);
        Assert.DoesNotContain("source-identifier-sensitive", serializedRecord, StringComparison.Ordinal);
        Assert.DoesNotContain("TEST_SECRET_SENTINEL_6F2B", serializedRecord, StringComparison.Ordinal);
        Assert.DoesNotContain("Authorization", serializedRecord, StringComparison.Ordinal);
        Assert.DoesNotContain("Copernicus__ClientSecret", serializedRecord, StringComparison.Ordinal);
        Assert.DoesNotContain("ConnectionStrings__DarkVessels", serializedRecord, StringComparison.Ordinal);
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task FindForOperatorAsync_WhenRequesterIsBuyerOrAnalystOrCorrelationIsUnknown_ReturnsNoRecord()
    {
        var service = await CreateSeededServiceAsync();

        var buyerRecord = await service.FindForOperatorAsync(
            CorrelationId,
            new RequestingUser("buyer-sensitive", "org-sensitive", PlatformRole.Buyer));
        var analystRecord = await service.FindForOperatorAsync(
            CorrelationId,
            new RequestingUser("analyst-a", "org-sensitive", PlatformRole.MaritimeAnalyst));
        var unknownRecord = await service.FindForOperatorAsync(
            Guid.Parse("a9a19515-330a-417a-b725-56c5f5ca5735"),
            new RequestingUser("operator-a", "platform", PlatformRole.PlatformOperator));

        Assert.Null(buyerRecord);
        Assert.Null(analystRecord);
        Assert.Null(unknownRecord);
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task FindForOperatorAsync_WhenPersistedFailureFieldsAreUntrusted_UsesOnlyTheFixedSafeFallback()
    {
        var service = await CreateSeededServiceAsync(useUntrustedFailureFields: true);

        var record = await service.FindForOperatorAsync(
            CorrelationId,
            new RequestingUser("operator-a", "platform", PlatformRole.PlatformOperator));

        var safeRecord = Assert.IsType<OperationalRecordView>(record);
        var failed = Assert.Single(safeRecord.Events, item => item.State == InvestigationState.Failed);

        Assert.Equal("unclassified", failed.FailureCategory);
        Assert.Equal("diagnostic_details_unavailable", failed.SafeMessageCode);
        Assert.Equal("A safe diagnostic detail is unavailable.", failed.SafeMessageText);

        var serializedRecord = JsonSerializer.Serialize(safeRecord);
        Assert.DoesNotContain(RedactionSentinel, serializedRecord, StringComparison.Ordinal);
        Assert.DoesNotContain("untrusted-category", serializedRecord, StringComparison.Ordinal);
        Assert.DoesNotContain("untrusted-code", serializedRecord, StringComparison.Ordinal);
    }

    private static async Task<OperationalRecordReadService> CreateSeededServiceAsync(
        bool useUntrustedFailureFields = false)
    {
        var options = DataSelectionDbContextOptions.CreateForPostgres(
            PostGisTestProfile.GetRequiredConnectionString());

        await using var database = new DataSelectionDbContext(options);
        await database.Database.EnsureCreatedAsync();
        await database.OperationalReviews.ExecuteDeleteAsync();
        await database.InvestigationResults.ExecuteDeleteAsync();
        await database.InvestigationEvents.ExecuteDeleteAsync();
        await database.Investigations.ExecuteDeleteAsync();
        await database.PurchaseOrders.ExecuteDeleteAsync();
        await database.DataSelections.ExecuteDeleteAsync();

        database.DataSelections.Add(new PersistedDataSelection
        {
            Id = SelectionId,
            OwnerUserId = "buyer-sensitive",
            OrganisationId = "org-sensitive",
            SourceMode = "fixture",
            StartDate = new DateOnly(2024, 9, 9),
            EndDate = new DateOnly(2024, 10, 9),
            RequestedCollections = ["sentinel-1"],
            AreaOfInterest = new GeometryFactory(new PrecisionModel(), srid: 4326).CreatePolygon(
            [
                new Coordinate(10.01, 56.01),
                new Coordinate(10.02, 56.01),
                new Coordinate(10.02, 56.02),
                new Coordinate(10.01, 56.02),
                new Coordinate(10.01, 56.01)
            ])
        });

        database.PurchaseOrders.Add(CreateFailedOrder(useUntrustedFailureFields));
        await database.SaveChangesAsync();

        return new OperationalRecordReadService(options, FixtureSafeMessageCatalog.LoadEmbedded());
    }

    private static PurchaseOrder CreateFailedOrder(bool useUntrustedFailureFields)
    {
        var order = PurchaseOrder.Create(
            id: OrderId,
            confirmation: new CheckoutConfirmation(
                ConfirmationId: Guid.Parse("bab89a4e-1c9b-4be8-9bf9-ee78faaec3dd"),
                SelectionId: SelectionId,
                SelectedOfferId: "offer-sensitive"),
            ownerUserId: "buyer-sensitive",
            organisationId: "org-sensitive",
            selectedOffer: new SelectedOfferSnapshot(
                SourceMode: "fixture",
                OfferId: "offer-sensitive",
                Collection: "sentinel-1",
                AcquiredAtUtc: new DateTimeOffset(2024, 9, 19, 10, 15, 0, TimeSpan.Zero),
                SourceIdentifier: "source-identifier-sensitive",
                SpatialContext: new OfferSpatialContext(10.01, 56.01, 10.02, 56.02),
                SimulatedQuote: new SimulatedQuote(
                    Currency: "DKK",
                    Amount: 1100m,
                    Label: "Simulated quote — no payment is taken"),
                FixtureOutcomeId: "fixture-outcome-sensitive"),
            investigationId: InvestigationId,
            correlationId: CorrelationId,
            timeProvider: new FixedTimeProvider(new DateTimeOffset(2026, 11, 11, 18, 0, 0, TimeSpan.Zero)));
        order.Investigation.StartAcquiring(
            new FixedTimeProvider(new DateTimeOffset(2026, 11, 11, 18, 0, 1, TimeSpan.Zero)));
        order.Investigation.StartProcessing(
            new FixedTimeProvider(new DateTimeOffset(2026, 11, 11, 18, 0, 2, TimeSpan.Zero)));

        if (useUntrustedFailureFields)
        {
            order.Investigation.MarkFailed(
                new FixedTimeProvider(new DateTimeOffset(2026, 11, 11, 18, 0, 3, TimeSpan.Zero)),
                $"untrusted-category-{RedactionSentinel}",
                $"untrusted-code-{RedactionSentinel}");
            return order;
        }

        new SafeOperationalDiagnosticRecorder(
            FixtureSafeMessageCatalog.LoadEmbedded(),
            NullLogger<SafeOperationalDiagnosticRecorder>.Instance)
            .RecordFailure(
                order.Investigation,
            new FixedTimeProvider(new DateTimeOffset(2026, 11, 11, 18, 0, 3, TimeSpan.Zero)),
            new RawDiagnosticInput(
                DiagnosticKind.RequestTimedOut,
                $"Authorization: Bearer {RedactionSentinel}; response body: {RedactionSentinel}",
                $"Copernicus__ClientSecret={RedactionSentinel}; ConnectionStrings__DarkVessels=Host=localhost;Password={RedactionSentinel}"));
        return order;
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
