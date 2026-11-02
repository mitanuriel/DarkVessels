using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Investigations;

namespace DarkVessels.Domain.Tests.Checkout;

public sealed class CheckoutConfirmationServiceTests
{
    [Fact]
    public void Confirm_WhenCalledTwiceWithSameConfirmationId_ReturnsOneOrderWithOneQueuedInvestigation()
    {
        var store = new InMemoryCheckoutConfirmationStore();
        var expectedOrderId = Guid.Parse("2a78b03d-2141-4316-a1db-296c9ed2a010");
        var unexpectedSecondOrderId = Guid.Parse("99523c13-8d57-4ed7-aa59-186b46c9d897");
        var availableOrderIds = new Queue<Guid>([expectedOrderId, unexpectedSecondOrderId]);
        var service = new CheckoutConfirmationService(store, availableOrderIds.Dequeue);
        var confirmation = new CheckoutConfirmation(
            ConfirmationId: "checkout-confirmation-001",
            SelectionId: "selection-valid-s1",
            SelectedOfferId: "offer-fixture-s1-001",
            OwnerUserId: "buyer-a",
            OrganisationId: "org-alpha");

        var firstOrder = service.Confirm(confirmation);
        var secondOrder = service.Confirm(confirmation);

        var storedOrder = Assert.Single(store.Orders);
        Assert.Equal(expectedOrderId, storedOrder.Id);
        Assert.Single(availableOrderIds);
        Assert.Equal(firstOrder.Id, secondOrder.Id);
        Assert.Equal("checkout-confirmation-001", storedOrder.CheckoutConfirmationId);
        Assert.Equal("selection-valid-s1", storedOrder.SelectionId);
        Assert.Equal("offer-fixture-s1-001", storedOrder.SelectedOfferId);
        Assert.Equal("buyer-a", storedOrder.OwnerUserId);
        Assert.Equal("org-alpha", storedOrder.OrganisationId);
        Assert.Equal(InvestigationState.Queued, storedOrder.Investigation.State);
        Assert.Same(firstOrder.Investigation, secondOrder.Investigation);
    }

    private sealed class InMemoryCheckoutConfirmationStore : ICheckoutConfirmationStore
    {
        public List<PurchaseOrder> Orders { get; } = [];

        public PurchaseOrder? FindByConfirmationId(string confirmationId) =>
            Orders.SingleOrDefault(order => order.CheckoutConfirmationId == confirmationId);

        public void Add(PurchaseOrder order) => Orders.Add(order);
    }
}
