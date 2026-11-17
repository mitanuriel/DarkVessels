namespace DarkVessels.Domain.Checkout;

/// <summary>
/// A deliberately narrow operational usability check by a maritime analyst.
/// It records delivery usability only; it is not a scientific assessment or a
/// vessel-detection conclusion.
/// </summary>
public sealed class OperationalReview
{
    private OperationalReview()
    {
    }

    private OperationalReview(
        string reviewerUserId,
        DateTimeOffset reviewedAtUtc,
        OperationalReviewStatus status)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reviewerUserId);

        if (reviewedAtUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("The operational review timestamp must be UTC.", nameof(reviewedAtUtc));
        }

        if (!OperationalReviewStatusValues.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(nameof(status), status, "The operational review status is unsupported.");
        }

        ReviewerUserId = reviewerUserId;
        ReviewedAtUtc = reviewedAtUtc;
        Status = status;
    }

    /// <summary>
    /// Also the primary key: an order has at most one immutable operational
    /// usability review in the current MVP scope.
    /// </summary>
    public Guid PurchaseOrderId { get; private set; }

    public string ReviewerUserId { get; private set; } = string.Empty;

    public DateTimeOffset ReviewedAtUtc { get; private set; }

    public OperationalReviewStatus Status { get; private set; }

    public static OperationalReview Record(
        string reviewerUserId,
        DateTimeOffset reviewedAtUtc,
        OperationalReviewStatus status) => new(reviewerUserId, reviewedAtUtc, status);

    internal void AttachToPurchaseOrder(Guid purchaseOrderId)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(purchaseOrderId, Guid.Empty);

        if (PurchaseOrderId != Guid.Empty)
        {
            throw new InvalidOperationException("An operational review is already linked to a purchase order.");
        }

        PurchaseOrderId = purchaseOrderId;
    }
}

public enum OperationalReviewStatus
{
    Usable,
    RequiresFollowUp
}

public static class OperationalReviewStatusValues
{
    public static bool IsDefined(OperationalReviewStatus status) =>
        status is OperationalReviewStatus.Usable or OperationalReviewStatus.RequiresFollowUp;
}
