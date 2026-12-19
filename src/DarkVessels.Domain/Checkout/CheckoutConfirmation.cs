using DarkVessels.Domain.Investigations;
using DarkVessels.Domain.Offers;

namespace DarkVessels.Domain.Checkout;

/// <summary>
/// The server-issued identity for one simulated checkout confirmation. It does
/// not carry requester identity, pricing, or fixture-case data from a browser.
/// </summary>
public sealed record CheckoutConfirmation
{
    public CheckoutConfirmation(Guid ConfirmationId, Guid SelectionId, string SelectedOfferId)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(ConfirmationId, Guid.Empty, "confirmationId");
        ArgumentOutOfRangeException.ThrowIfEqual(SelectionId, Guid.Empty, "selectionId");
        ArgumentException.ThrowIfNullOrWhiteSpace(SelectedOfferId);

        this.ConfirmationId = ConfirmationId;
        this.SelectionId = SelectionId;
        this.SelectedOfferId = SelectedOfferId;
    }

    public Guid ConfirmationId { get; }

    public Guid SelectionId { get; }

    public string SelectedOfferId { get; }
}

/// <summary>
/// A display-only fixture quote. It deliberately has no payment-provider
/// reference or payment state.
/// </summary>
public sealed record SimulatedQuote
{
    private SimulatedQuote()
    {
    }

    public SimulatedQuote(string Currency, decimal Amount, string Label)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(Currency);
        ArgumentException.ThrowIfNullOrWhiteSpace(Label);

        if (Currency.Length != 3 ||
            Currency.Any(character => !char.IsAsciiLetter(character)) ||
            !string.Equals(Currency, Currency.ToUpperInvariant(), StringComparison.Ordinal))
        {
            throw new ArgumentException("The simulated quote currency must be an uppercase three-letter code.", nameof(Currency));
        }

        if (Amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(Amount), "The simulated quote amount must be positive.");
        }

        if (!Label.Contains("simulated", StringComparison.OrdinalIgnoreCase) ||
            !Label.Contains("no payment", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "The quote must be explicitly labelled as simulated with no payment.",
                nameof(Label));
        }

        this.Currency = Currency;
        this.Amount = Amount;
        this.Label = Label;
    }

    public string Currency { get; private set; } = string.Empty;

    public decimal Amount { get; private set; }

    public string Label { get; private set; } = string.Empty;
}

/// <summary>
/// A server-trusted immutable copy of the single catalogue offer chosen at
/// confirmation time. Fixture-case identity is deliberately absent.
/// </summary>
public sealed record SelectedOfferSnapshot
{
    private const string FixtureSourceMode = "fixture";
    private const string LiveSourceMode = "live";

    private SelectedOfferSnapshot()
    {
    }

    public SelectedOfferSnapshot(
        string SourceMode,
        string OfferId,
        string Collection,
        DateTimeOffset AcquiredAtUtc,
        string SourceIdentifier,
        OfferSpatialContext SpatialContext,
        SimulatedQuote SimulatedQuote,
        string? FixtureOutcomeId,
        double? TileCloudPercent = null)
    {
        if (!string.Equals(SourceMode, FixtureSourceMode, StringComparison.Ordinal) &&
            !string.Equals(SourceMode, LiveSourceMode, StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "The selected offer source mode must be fixture or live.",
                nameof(SourceMode));
        }

        if (string.Equals(SourceMode, FixtureSourceMode, StringComparison.Ordinal) &&
            string.IsNullOrWhiteSpace(FixtureOutcomeId))
        {
            throw new ArgumentException(
                "A fixture selected offer requires a fixture outcome identifier.",
                nameof(FixtureOutcomeId));
        }

        if (string.Equals(SourceMode, LiveSourceMode, StringComparison.Ordinal) &&
            FixtureOutcomeId is not null)
        {
            throw new ArgumentException(
                "A live selected offer cannot carry a fixture outcome identifier.",
                nameof(FixtureOutcomeId));
        }

        this.SourceMode = SourceMode;
        this.OfferId = OfferId;
        this.Collection = Collection;
        this.AcquiredAtUtc = AcquiredAtUtc;
        this.SourceIdentifier = SourceIdentifier;
        this.SpatialContext = SpatialContext;
        this.SimulatedQuote = SimulatedQuote;
        this.FixtureOutcomeId = FixtureOutcomeId;
        this.TileCloudPercent = TileCloudPercent;
    }

    public string SourceMode { get; private set; } = string.Empty;

    public string OfferId { get; private set; } = string.Empty;

    public string Collection { get; private set; } = string.Empty;

    public DateTimeOffset AcquiredAtUtc { get; private set; }

    public string SourceIdentifier { get; private set; } = string.Empty;

    public OfferSpatialContext SpatialContext { get; private set; } = null!;

    public SimulatedQuote SimulatedQuote { get; private set; } = null!;

    public string? FixtureOutcomeId { get; private set; }

    public double? TileCloudPercent { get; private set; }
}

/// <summary>
/// One simulated purchase and its only queued investigation. The aggregate is
/// constructed from a server-authorised selection, offer, and requester.
/// </summary>
public sealed class PurchaseOrder
{
    private PurchaseOrder()
    {
    }

    private PurchaseOrder(
        Guid id,
        CheckoutConfirmation confirmation,
        string ownerUserId,
        string organisationId,
        SelectedOfferSnapshot selectedOffer,
        Guid investigationId,
        Guid correlationId,
        TimeProvider timeProvider)
    {
        Validate(
            id,
            confirmation,
            ownerUserId,
            organisationId,
            selectedOffer,
            investigationId,
            correlationId,
            timeProvider);

        Id = id;
        CheckoutConfirmationId = confirmation.ConfirmationId;
        SelectionId = confirmation.SelectionId;
        OwnerUserId = ownerUserId;
        OrganisationId = organisationId;
        SelectedOffer = selectedOffer;
        Investigation = Investigation.CreateQueued(
            investigationId,
            correlationId,
            selectedOffer.SourceMode,
            selectedOffer.FixtureOutcomeId,
            timeProvider);
        Investigation.AttachToPurchaseOrder(id);
    }

    public Guid Id { get; private set; }

    public Guid CheckoutConfirmationId { get; private set; }

    public Guid SelectionId { get; private set; }

    public string OwnerUserId { get; private set; } = string.Empty;

    public string OrganisationId { get; private set; } = string.Empty;

    public SelectedOfferSnapshot SelectedOffer { get; private set; } = null!;

    public Investigation Investigation { get; private set; } = null!;

    /// <summary>
    /// The single immutable operational-usability check for a terminal order.
    /// It is separate from the provider result and therefore cannot revise its
    /// provenance, preview, lifecycle, or acquisition conclusion.
    /// </summary>
    public OperationalReview? OperationalReview { get; private set; }

    public static PurchaseOrder Create(
        Guid id,
        CheckoutConfirmation confirmation,
        string ownerUserId,
        string organisationId,
        SelectedOfferSnapshot selectedOffer,
        Guid investigationId,
        Guid correlationId,
        TimeProvider timeProvider) => new(
            id,
            confirmation,
            ownerUserId,
            organisationId,
            selectedOffer,
            investigationId,
            correlationId,
            timeProvider);

    public void RecordOperationalReview(OperationalReview operationalReview)
    {
        ArgumentNullException.ThrowIfNull(operationalReview);

        if (Investigation.State is not (
                InvestigationState.Succeeded or
                InvestigationState.NoData or
                InvestigationState.Failed))
        {
            throw new InvalidOperationException(
                "An operational review can be recorded only after an order reaches a terminal state.");
        }

        if (OperationalReview is not null)
        {
            throw new InvalidOperationException("A purchase order already has an operational review.");
        }

        operationalReview.AttachToPurchaseOrder(Id);
        OperationalReview = operationalReview;
    }

    private static void Validate(
        Guid id,
        CheckoutConfirmation confirmation,
        string ownerUserId,
        string organisationId,
        SelectedOfferSnapshot selectedOffer,
        Guid investigationId,
        Guid correlationId,
        TimeProvider timeProvider)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(id, Guid.Empty);
        ArgumentNullException.ThrowIfNull(confirmation);
        ArgumentException.ThrowIfNullOrWhiteSpace(ownerUserId);
        ArgumentException.ThrowIfNullOrWhiteSpace(organisationId);
        ArgumentNullException.ThrowIfNull(selectedOffer);
        ArgumentOutOfRangeException.ThrowIfEqual(investigationId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(correlationId, Guid.Empty);
        ArgumentNullException.ThrowIfNull(timeProvider);

        ArgumentException.ThrowIfNullOrWhiteSpace(selectedOffer.SourceMode);
        ArgumentException.ThrowIfNullOrWhiteSpace(selectedOffer.OfferId);
        ArgumentException.ThrowIfNullOrWhiteSpace(selectedOffer.Collection);
        ArgumentException.ThrowIfNullOrWhiteSpace(selectedOffer.SourceIdentifier);
        ArgumentNullException.ThrowIfNull(selectedOffer.SpatialContext);
        ArgumentNullException.ThrowIfNull(selectedOffer.SimulatedQuote);
        if (string.Equals(selectedOffer.SourceMode, "fixture", StringComparison.Ordinal))
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(selectedOffer.FixtureOutcomeId);
        }

        if (!string.Equals(
                confirmation.SelectedOfferId,
                selectedOffer.OfferId,
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "The selected offer snapshot must match the checkout confirmation.",
                nameof(selectedOffer));
        }

        if (selectedOffer.AcquiredAtUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("The selected offer acquisition time must be UTC.", nameof(selectedOffer));
        }

    }
}
