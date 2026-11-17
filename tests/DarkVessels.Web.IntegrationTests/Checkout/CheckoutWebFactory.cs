using DarkVessels.Domain.Access;
using DarkVessels.Domain.Checkout;
using DarkVessels.Infrastructure.Checkout;
using DarkVessels.Infrastructure.Orders;
using DarkVessels.Infrastructure.Reviews;
using DarkVessels.Web.Checkout;
using DarkVessels.Web.IntegrationTests.Selections;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DarkVessels.Web.IntegrationTests.Checkout;

public sealed class CheckoutWebFactory : SelectionReviewWebFactory
{
    public RecordingCheckoutEnvelopeProtector EnvelopeProtector { get; }

    public RecordingCheckoutConfirmationService CheckoutService { get; }

    public RecordingPurchaseOrderReadService OrderReadService { get; }

    public RecordingOperationalReviewService OperationalReviewService { get; }

    public CheckoutWebFactory()
    {
        EnvelopeProtector = new RecordingCheckoutEnvelopeProtector(CallSequence);
        CheckoutService = new RecordingCheckoutConfirmationService(CallSequence);
        OrderReadService = new RecordingPurchaseOrderReadService(CallSequence);
        OperationalReviewService = new RecordingOperationalReviewService(CallSequence);
    }

    public void ResetCheckoutServices()
    {
        ResetReviewServices();
        EnvelopeProtector.Reset();
        CheckoutService.Reset();
        OrderReadService.Reset();
        OperationalReviewService.Reset();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ICheckoutConfirmationEnvelopeProtector>();
            services.AddSingleton<ICheckoutConfirmationEnvelopeProtector>(EnvelopeProtector);
            services.RemoveAll<ICheckoutConfirmationService>();
            services.AddSingleton<ICheckoutConfirmationService>(CheckoutService);
            services.RemoveAll<IPurchaseOrderReadService>();
            services.AddSingleton<IPurchaseOrderReadService>(OrderReadService);
            services.RemoveAll<IOperationalReviewService>();
            services.AddSingleton<IOperationalReviewService>(OperationalReviewService);
        });
    }
}

public sealed record RecordedCheckoutConfirmation(
    RequestingUser Requester,
    CheckoutConfirmation Confirmation);

public sealed class RecordingCheckoutEnvelopeProtector(List<string> callSequence)
    : ICheckoutConfirmationEnvelopeProtector
{
    private readonly Dictionary<string, RecordedCheckoutConfirmation> _envelopes = new(StringComparer.Ordinal);
    private int _nextEnvelopeNumber;

    public IReadOnlyList<RecordedCheckoutConfirmation> ProtectedConfirmations =>
        _envelopes.Values.ToArray();

    public string Protect(CheckoutConfirmation confirmation, RequestingUser requester)
    {
        ArgumentNullException.ThrowIfNull(confirmation);
        ArgumentNullException.ThrowIfNull(requester);

        callSequence.Add("protect");
        var envelope = $"checkout-envelope-{++_nextEnvelopeNumber}";
        _envelopes.Add(envelope, new RecordedCheckoutConfirmation(requester, confirmation));
        return envelope;
    }

    public bool TryUnprotect(
        string protectedEnvelope,
        RequestingUser requester,
        out CheckoutConfirmation confirmation)
    {
        ArgumentNullException.ThrowIfNull(requester);
        callSequence.Add("unprotect");
        if (_envelopes.TryGetValue(protectedEnvelope, out var recorded) &&
            recorded.Requester == requester)
        {
            confirmation = recorded.Confirmation;
            return true;
        }

        confirmation = null!;
        return false;
    }

    public void Reset()
    {
        _envelopes.Clear();
        _nextEnvelopeNumber = 0;
    }
}

public sealed class RecordingCheckoutConfirmationService(List<string> callSequence)
    : ICheckoutConfirmationService
{
    private readonly List<RecordedCheckoutConfirmation> _confirmations = [];

    public IReadOnlyList<RecordedCheckoutConfirmation> Confirmations => _confirmations;

    public CheckoutConfirmationResult Result { get; set; } = CheckoutConfirmationResult.Unavailable;

    public Task<CheckoutConfirmationResult> ConfirmAsync(
        RequestingUser requester,
        CheckoutConfirmation confirmation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requester);
        ArgumentNullException.ThrowIfNull(confirmation);

        callSequence.Add("confirm");
        _confirmations.Add(new RecordedCheckoutConfirmation(requester, confirmation));
        return Task.FromResult(Result);
    }

    public void Reset()
    {
        _confirmations.Clear();
        Result = CheckoutConfirmationResult.Unavailable;
    }
}

public sealed record RecordedOrderRead(Guid OrderId, RequestingUser Requester);

public sealed record RecordedOrderListRead(RequestingUser Requester);

public sealed class RecordingPurchaseOrderReadService(List<string> callSequence) : IPurchaseOrderReadService
{
    private readonly List<RecordedOrderRead> _requests = [];
    private readonly List<RecordedOrderListRead> _listRequests = [];

    public PurchaseOrder? Result { get; set; }

    public IReadOnlyList<VisiblePurchaseOrderSummary> ListResult { get; set; } = [];

    public IReadOnlyList<RecordedOrderRead> Requests => _requests;

    public IReadOnlyList<RecordedOrderListRead> ListRequests => _listRequests;

    public Task<IReadOnlyList<VisiblePurchaseOrderSummary>> ListVisibleAsync(
        RequestingUser requester,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requester);

        callSequence.Add("order-list-read");
        _listRequests.Add(new RecordedOrderListRead(requester));
        return Task.FromResult(ListResult);
    }

    public Task<PurchaseOrder?> FindVisibleAsync(
        Guid orderId,
        RequestingUser requester,
        CancellationToken cancellationToken = default)
    {
        callSequence.Add("order-read");
        _requests.Add(new RecordedOrderRead(orderId, requester));
        return Task.FromResult(Result);
    }

    public void Reset()
    {
        _requests.Clear();
        _listRequests.Clear();
        Result = null;
        ListResult = [];
    }
}

public sealed record RecordedOperationalReview(
    Guid OrderId,
    RequestingUser Requester,
    OperationalReviewStatus Status);

public sealed class RecordingOperationalReviewService(List<string> callSequence) : IOperationalReviewService
{
    private readonly List<RecordedOperationalReview> _requests = [];

    public IReadOnlyList<RecordedOperationalReview> Requests => _requests;

    public OperationalReviewRecordingResult Result { get; set; } = OperationalReviewRecordingResult.Unavailable;

    public Task<OperationalReviewRecordingResult> RecordAsync(
        Guid orderId,
        RequestingUser requester,
        OperationalReviewStatus status,
        CancellationToken cancellationToken = default)
    {
        callSequence.Add("operational-review-record");
        _requests.Add(new RecordedOperationalReview(orderId, requester, status));
        return Task.FromResult(Result);
    }

    public void Reset()
    {
        _requests.Clear();
        Result = OperationalReviewRecordingResult.Unavailable;
    }
}
