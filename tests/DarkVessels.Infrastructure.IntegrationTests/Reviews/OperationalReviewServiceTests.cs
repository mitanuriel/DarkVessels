using DarkVessels.Domain.Access;
using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Investigations;
using DarkVessels.Domain.Offers;
using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Infrastructure.Reviews;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace DarkVessels.Infrastructure.IntegrationTests.Reviews;

[Collection("PostGIS")]
public sealed class OperationalReviewServiceTests
{
    private static readonly Guid SelectionId = Guid.Parse("c5486db8-a4d3-47c1-83b5-87f0384e055b");
    private static readonly Guid TerminalOrderId = Guid.Parse("75f10d69-0d96-449b-bf17-a89f9990d59f");
    private static readonly Guid QueuedOrderId = Guid.Parse("6744d6a6-c8f7-4a75-8e9d-25d1d6a432ac");
    private static readonly DateTimeOffset ReviewedAtUtc = new(2026, 11, 17, 12, 30, 0, TimeSpan.Zero);

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task RecordAsync_WhenSameOrganisationAnalystReviewsTerminalOrder_PersistsTheSeparateImmutableRecord()
    {
        var options = await CreateSeededOptionsAsync();
        var service = new OperationalReviewService(options, new FixedTimeProvider(ReviewedAtUtc));

        var result = await service.RecordAsync(
            TerminalOrderId,
            new RequestingUser("analyst-a", "org-alpha", PlatformRole.MaritimeAnalyst),
            OperationalReviewStatus.RequiresFollowUp);

        Assert.Equal(OperationalReviewRecordingResult.Recorded, result);
        await using var database = new DataSelectionDbContext(options);
        var order = await database.PurchaseOrders
            .AsNoTracking()
            .Include(item => item.Investigation)
            .ThenInclude(investigation => investigation.Result)
            .Include(item => item.OperationalReview)
            .SingleAsync(item => item.Id == TerminalOrderId);
        var review = Assert.IsType<OperationalReview>(order.OperationalReview);

        Assert.Equal("analyst-a", review.ReviewerUserId);
        Assert.Equal(ReviewedAtUtc, review.ReviewedAtUtc);
        Assert.Equal(OperationalReviewStatus.RequiresFollowUp, review.Status);
        Assert.Equal(TerminalOrderId, review.PurchaseOrderId);
        Assert.Equal(InvestigationState.Succeeded, order.Investigation.State);
        Assert.Equal("fixture-result-review", Assert.IsType<InvestigationResult>(order.Investigation.Result).ResultId);
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task RecordAsync_WhenRoleOrganisationOrLifecycleIsInvalid_ReturnsUnavailableWithoutReview()
    {
        var options = await CreateSeededOptionsAsync();
        var service = new OperationalReviewService(options, new FixedTimeProvider(ReviewedAtUtc));

        var buyerResult = await service.RecordAsync(
            TerminalOrderId,
            new RequestingUser("buyer-a", "org-alpha", PlatformRole.Buyer),
            OperationalReviewStatus.Usable);
        var crossOrganisationResult = await service.RecordAsync(
            TerminalOrderId,
            new RequestingUser("analyst-b", "org-beta", PlatformRole.MaritimeAnalyst),
            OperationalReviewStatus.Usable);
        var queuedResult = await service.RecordAsync(
            QueuedOrderId,
            new RequestingUser("analyst-a", "org-alpha", PlatformRole.MaritimeAnalyst),
            OperationalReviewStatus.Usable);

        Assert.Equal(OperationalReviewRecordingResult.Unavailable, buyerResult);
        Assert.Equal(OperationalReviewRecordingResult.Unavailable, crossOrganisationResult);
        Assert.Equal(OperationalReviewRecordingResult.Unavailable, queuedResult);
        await using var database = new DataSelectionDbContext(options);
        Assert.Empty(await database.OperationalReviews.ToListAsync());
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task RecordAsync_WhenAReviewAlreadyExists_ReportsItWithoutOverwritingTheFirstRecord()
    {
        var options = await CreateSeededOptionsAsync();
        var service = new OperationalReviewService(options, new FixedTimeProvider(ReviewedAtUtc));
        var analyst = new RequestingUser("analyst-a", "org-alpha", PlatformRole.MaritimeAnalyst);

        var firstResult = await service.RecordAsync(
            TerminalOrderId,
            analyst,
            OperationalReviewStatus.Usable);
        var secondResult = await service.RecordAsync(
            TerminalOrderId,
            analyst,
            OperationalReviewStatus.RequiresFollowUp);

        Assert.Equal(OperationalReviewRecordingResult.Recorded, firstResult);
        Assert.Equal(OperationalReviewRecordingResult.AlreadyRecorded, secondResult);
        await using var database = new DataSelectionDbContext(options);
        var review = await database.OperationalReviews.SingleAsync();
        Assert.Equal(OperationalReviewStatus.Usable, review.Status);
        Assert.Equal(ReviewedAtUtc, review.ReviewedAtUtc);
    }

    private static async Task<DbContextOptions<DataSelectionDbContext>> CreateSeededOptionsAsync()
    {
        var options = DataSelectionDbContextOptions.CreateForPostgres(
            PostGisTestProfile.GetRequiredConnectionString());
        await using var database = new DataSelectionDbContext(options);
        await database.Database.EnsureCreatedAsync();
        await database.OperationalReviews.ExecuteDeleteAsync();
        await database.InvestigationEvents.ExecuteDeleteAsync();
        await database.Investigations.ExecuteDeleteAsync();
        await database.PurchaseOrders.ExecuteDeleteAsync();
        await database.DataSelections.ExecuteDeleteAsync();

        database.DataSelections.Add(CreateSelection());
        database.PurchaseOrders.AddRange(CreateSucceededOrder(), CreateQueuedOrder());
        await database.SaveChangesAsync();
        return options;
    }

    private static PersistedDataSelection CreateSelection() => new()
    {
        Id = SelectionId,
        OwnerUserId = "buyer-a",
        OrganisationId = "org-alpha",
        SourceMode = "fixture",
        StartDate = new DateOnly(2024, 9, 9),
        EndDate = new DateOnly(2024, 10, 9),
        RequestedCollections = ["sentinel-1"],
        AreaOfInterest = new GeometryFactory(new PrecisionModel(), srid: 4326).CreatePolygon(
        [
            new Coordinate(10.0000, 56.0000),
            new Coordinate(10.0020, 56.0000),
            new Coordinate(10.0020, 56.0020),
            new Coordinate(10.0000, 56.0020),
            new Coordinate(10.0000, 56.0000)
        ])
    };

    private static PurchaseOrder CreateQueuedOrder() => CreateOrder(QueuedOrderId);

    private static PurchaseOrder CreateSucceededOrder()
    {
        var order = CreateOrder(TerminalOrderId);
        var acquiringAtUtc = new DateTimeOffset(2026, 11, 17, 11, 0, 0, TimeSpan.Zero);
        order.Investigation.StartAcquiring(new FixedTimeProvider(acquiringAtUtc));
        order.Investigation.StartProcessing(new FixedTimeProvider(acquiringAtUtc.AddSeconds(1)));
        order.Investigation.CompleteSucceeded(
            new FixedTimeProvider(acquiringAtUtc.AddSeconds(3)),
            InvestigationResult.Create(
                resultId: "fixture-result-review",
                sourceMode: "fixture",
                sourceIdentifier: "fixture-s1-review",
                acquiredAtUtc: new DateTimeOffset(2024, 9, 19, 10, 15, 0, TimeSpan.Zero),
                previewReference: "fixture://v1/previews/fixture-s1-demo.svg",
                processingSummary: "Simulated fixture processing; no vessel-detection model was run.",
                markerSetId: "markers-fixture-s1-success"));
        return order;
    }

    private static PurchaseOrder CreateOrder(Guid orderId) => PurchaseOrder.Create(
        id: orderId,
        confirmation: new CheckoutConfirmation(
            ConfirmationId: Guid.NewGuid(),
            SelectionId: SelectionId,
            SelectedOfferId: $"offer-{orderId:D}"),
        ownerUserId: "buyer-a",
        organisationId: "org-alpha",
        selectedOffer: new SelectedOfferSnapshot(
            SourceMode: "fixture",
            OfferId: $"offer-{orderId:D}",
            Collection: "sentinel-1",
            AcquiredAtUtc: new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero),
            SourceIdentifier: "fixture-s1-review",
            SpatialContext: new OfferSpatialContext(10.0000, 56.0000, 10.0100, 56.0100),
            SimulatedQuote: new SimulatedQuote(
                Currency: "DKK",
                Amount: 1250m,
                Label: "Simulated quote — no payment is taken"),
            FixtureOutcomeId: "outcome-success-s1"),
        investigationId: Guid.NewGuid(),
        correlationId: Guid.NewGuid(),
        timeProvider: new FixedTimeProvider(new DateTimeOffset(2026, 11, 17, 10, 59, 0, TimeSpan.Zero)));

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
