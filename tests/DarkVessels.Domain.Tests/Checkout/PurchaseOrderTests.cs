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

    private static SelectedOfferSnapshot CreateSelectedOffer() => new(
        SourceMode: "fixture",
        OfferId: "offer-fixture-s1-002",
        Collection: "sentinel-1",
        AcquiredAtUtc: new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero),
        SourceIdentifier: "fixture-s1-dk-002",
        SpatialContext: new OfferSpatialContext(10.02, 56, 10.03, 56.01),
        SimulatedQuote: new SimulatedQuote(
            Currency: "DKK",
            Amount: 1250m,
            Label: "Simulated quote — no payment is taken"),
        FixtureOutcomeId: "outcome-success-s1");

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
