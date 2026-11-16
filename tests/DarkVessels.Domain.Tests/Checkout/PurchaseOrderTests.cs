using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Investigations;
using DarkVessels.Domain.Offers;

namespace DarkVessels.Domain.Tests.Checkout;

public sealed class PurchaseOrderTests
{
    [Fact]
    public void Create_WhenTrustedConfirmationAndOfferSnapshotAreValid_CreatesOneLinkedQueuedInvestigation()
    {
        var orderId = Guid.Parse("2a78b03d-2141-4316-a1db-296c9ed2a010");
        var investigationId = Guid.Parse("03897653-1836-4cf3-b770-a8ed9d13d280");
        var correlationId = Guid.Parse("ab447c1c-5d0d-45f7-8ae3-78036be3542b");
        var confirmation = new CheckoutConfirmation(
            ConfirmationId: Guid.Parse("13d29f41-24a8-4c81-a460-6e1c032290c6"),
            SelectionId: Guid.Parse("a3770d98-0a2b-41aa-a79d-03c4e1ef571f"),
            SelectedOfferId: "offer-fixture-s1-002");
        var selectedOffer = CreateSelectedOffer();

        var order = PurchaseOrder.Create(
            orderId,
            confirmation,
            ownerUserId: "buyer-a",
            organisationId: "org-alpha",
            selectedOffer,
            investigationId,
            correlationId,
            new FixedTimeProvider(new DateTimeOffset(2026, 11, 11, 19, 20, 0, TimeSpan.Zero)));

        Assert.Equal(orderId, order.Id);
        Assert.Equal(confirmation.ConfirmationId, order.CheckoutConfirmationId);
        Assert.Equal(confirmation.SelectionId, order.SelectionId);
        Assert.Equal("buyer-a", order.OwnerUserId);
        Assert.Equal("org-alpha", order.OrganisationId);
        Assert.Equal(selectedOffer, order.SelectedOffer);
        Assert.Equal("offer-fixture-s1-002", order.SelectedOffer.OfferId);
        Assert.Equal("DKK", order.SelectedOffer.SimulatedQuote.Currency);
        Assert.Equal(1250m, order.SelectedOffer.SimulatedQuote.Amount);
        Assert.Equal("outcome-success-s1", order.SelectedOffer.FixtureOutcomeId);
        Assert.Equal(investigationId, order.Investigation.Id);
        Assert.Equal(correlationId, order.Investigation.CorrelationId);
        Assert.Equal(orderId, order.Investigation.PurchaseOrderId);
        Assert.Equal("fixture", order.Investigation.SourceMode);
        Assert.Equal("outcome-success-s1", order.Investigation.FixtureOutcome);
        Assert.Equal(InvestigationState.Queued, order.Investigation.State);
    }

    [Fact]
    public void Create_WhenLiveOfferHasNoFixtureOutcome_CreatesALiveInvestigationWithoutFixtureState()
    {
        var selectedOffer = CreateLiveSelectedOffer();
        var confirmation = new CheckoutConfirmation(
            ConfirmationId: Guid.Parse("21adca8c-5a63-4ca9-84b8-26699e1845f0"),
            SelectionId: Guid.Parse("7327245b-d722-4d84-8e74-8b351397317b"),
            SelectedOfferId: selectedOffer.OfferId);

        var order = PurchaseOrder.Create(
            id: Guid.Parse("57b6286c-bae5-4195-a05b-05e12fced4ce"),
            confirmation,
            ownerUserId: "buyer-a",
            organisationId: "org-alpha",
            selectedOffer,
            investigationId: Guid.Parse("60524c96-2afb-4d6d-9c61-8c67c35816c7"),
            correlationId: Guid.Parse("44123909-4d5c-4c13-8dbb-eb9e38e7c28b"),
            new FixedTimeProvider(new DateTimeOffset(2026, 11, 16, 10, 0, 0, TimeSpan.Zero)));

        Assert.Equal("live", order.SelectedOffer.SourceMode);
        Assert.Null(order.SelectedOffer.FixtureOutcomeId);
        Assert.Equal("live", order.Investigation.SourceMode);
        Assert.Null(order.Investigation.FixtureOutcome);
        Assert.Equal(InvestigationState.Queued, order.Investigation.State);
    }

    [Theory]
    [InlineData("fixture", null, "FixtureOutcomeId")]
    [InlineData("fixture", "", "FixtureOutcomeId")]
    [InlineData("live", "outcome-success-s1", "FixtureOutcomeId")]
    [InlineData("live", "", "FixtureOutcomeId")]
    [InlineData("unknown", null, "SourceMode")]
    [InlineData("Fixture", "outcome-success-s1", "SourceMode")]
    public void SelectedOfferSnapshot_WhenSourceAndFixtureOutcomeShapeIsMixedOrUnknown_RejectsIt(
        string sourceMode,
        string? fixtureOutcomeId,
        string expectedParameter)
    {
        var exception = Assert.Throws<ArgumentException>(() => CreateSelectedOffer(
            sourceMode,
            fixtureOutcomeId));

        Assert.Equal(expectedParameter, exception.ParamName);
    }

    [Fact]
    public void CheckoutConfirmation_WhenConfirmationOrSelectionIdIsEmpty_RejectsTheUnusableCommand()
    {
        var validConfirmationId = Guid.Parse("13d29f41-24a8-4c81-a460-6e1c032290c6");
        var validSelectionId = Guid.Parse("a3770d98-0a2b-41aa-a79d-03c4e1ef571f");

        var emptyConfirmationId = Assert.Throws<ArgumentOutOfRangeException>(
            () => new CheckoutConfirmation(Guid.Empty, validSelectionId, "offer-fixture-s1-002"));
        var emptySelectionId = Assert.Throws<ArgumentOutOfRangeException>(
            () => new CheckoutConfirmation(validConfirmationId, Guid.Empty, "offer-fixture-s1-002"));

        Assert.Equal("confirmationId", emptyConfirmationId.ParamName);
        Assert.Equal("selectionId", emptySelectionId.ParamName);
    }

    [Fact]
    public void SimulatedQuote_WhenItIsNotExplicitlySimulated_RejectsTheValueObject()
    {
        var exception = Assert.Throws<ArgumentException>(() => new SimulatedQuote(
            Currency: "DKK",
            Amount: 1250m,
            Label: "Quoted price"));

        Assert.Contains("simulated", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static SelectedOfferSnapshot CreateSelectedOffer(
        string sourceMode = "fixture",
        string? fixtureOutcomeId = "outcome-success-s1") => new(
        SourceMode: sourceMode,
        OfferId: "offer-fixture-s1-002",
        Collection: "sentinel-1",
        AcquiredAtUtc: new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero),
        SourceIdentifier: "fixture-s1-dk-002",
        SpatialContext: new OfferSpatialContext(10.02, 56, 10.03, 56.01),
        SimulatedQuote: new SimulatedQuote(
            Currency: "DKK",
            Amount: 1250m,
            Label: "Simulated quote — no payment is taken"),
        FixtureOutcomeId: fixtureOutcomeId);

    private static SelectedOfferSnapshot CreateLiveSelectedOffer() => new(
        SourceMode: "live",
        OfferId: "offer-live-s1-001",
        Collection: "sentinel-1",
        AcquiredAtUtc: new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero),
        SourceIdentifier: "S1A_IW_GRDH_1SDV_20240917T054321",
        SpatialContext: new OfferSpatialContext(10.02, 56, 10.03, 56.01),
        SimulatedQuote: new SimulatedQuote(
            Currency: "DKK",
            Amount: 1250m,
            Label: "Simulated quote — no payment is taken"),
        FixtureOutcomeId: null);

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
