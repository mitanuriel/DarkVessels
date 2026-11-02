using DarkVessels.Domain.Investigations;

namespace DarkVessels.Domain.Checkout;

public sealed record CheckoutConfirmation(
    string ConfirmationId,
    string SelectionId,
    string SelectedOfferId,
    string OwnerUserId,
    string OrganisationId);

public interface ICheckoutConfirmationStore
{
    PurchaseOrder? FindByConfirmationId(string confirmationId);

    void Add(PurchaseOrder order);
}

public sealed class CheckoutConfirmationService
{
    private readonly ICheckoutConfirmationStore _store;
    private readonly Func<Guid> _createOrderId;

    public CheckoutConfirmationService(
        ICheckoutConfirmationStore store,
        Func<Guid> createOrderId)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(createOrderId);

        _store = store;
        _createOrderId = createOrderId;
    }

    public PurchaseOrder Confirm(CheckoutConfirmation confirmation)
    {
        ArgumentNullException.ThrowIfNull(confirmation);

        var existingOrder = _store.FindByConfirmationId(confirmation.ConfirmationId);
        if (existingOrder is not null)
        {
            return existingOrder;
        }

        var order = PurchaseOrder.Create(_createOrderId(), confirmation);
        _store.Add(order);

        return order;
    }
}

public sealed class PurchaseOrder
{
    private PurchaseOrder(Guid id, CheckoutConfirmation confirmation)
    {
        Id = id;
        CheckoutConfirmationId = confirmation.ConfirmationId;
        SelectionId = confirmation.SelectionId;
        SelectedOfferId = confirmation.SelectedOfferId;
        OwnerUserId = confirmation.OwnerUserId;
        OrganisationId = confirmation.OrganisationId;
        Investigation = Investigation.CreateQueued();
    }

    public Guid Id { get; }

    public string CheckoutConfirmationId { get; }

    public string SelectionId { get; }

    public string SelectedOfferId { get; }

    public string OwnerUserId { get; }

    public string OrganisationId { get; }

    public Investigation Investigation { get; }

    public static PurchaseOrder Create(Guid id, CheckoutConfirmation confirmation)
    {
        ArgumentNullException.ThrowIfNull(confirmation);

        return new PurchaseOrder(id, confirmation);
    }
}
