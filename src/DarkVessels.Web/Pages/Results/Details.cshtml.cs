using DarkVessels.Domain.Access;
using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Investigations;
using DarkVessels.Infrastructure.Access;
using DarkVessels.Infrastructure.Orders;
using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Web.Identity;
using DarkVessels.Web.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DarkVessels.Web.Pages.Results;

[Authorize(Roles = nameof(PlatformRole.Buyer) + "," + nameof(PlatformRole.MaritimeAnalyst))]
public sealed class DetailsModel(
    RequestingUserFactory requestingUserFactory,
    IPurchaseOrderReadService purchaseOrderReadService,
    IDataSelectionReadService dataSelectionReadService,
    IResultPreviewProvider resultPreviewProvider) : PageModel
{
    public ResultReviewView? Result { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid orderId, CancellationToken cancellationToken)
    {
        if (orderId == Guid.Empty)
        {
            return NotFound();
        }

        try
        {
            var requester = requestingUserFactory.Create(User);
            var order = await purchaseOrderReadService.FindVisibleAsync(orderId, requester, cancellationToken);
            if (!TryGetSucceededResult(order, out var investigationResult))
            {
                return NotFound();
            }

            var selection = await dataSelectionReadService.FindVisibleAsync(
                order!.SelectionId,
                requester,
                cancellationToken);
            if (selection is null)
            {
                return NotFound();
            }

            Result = ResultReviewView.Create(
                order,
                selection,
                investigationResult,
                resultPreviewProvider.Find(investigationResult.PreviewReference) is not null);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }

        return Page();
    }

    private static bool TryGetSucceededResult(
        PurchaseOrder? order,
        out InvestigationResult investigationResult)
    {
        if (order?.Investigation.State == InvestigationState.Succeeded &&
            order.Investigation.Result is not null)
        {
            investigationResult = order.Investigation.Result;
            return true;
        }

        investigationResult = null!;
        return false;
    }
}

public sealed record ResultReviewView(
    InvestigationState State,
    string SourceMode,
    string Collection,
    string SourceIdentifier,
    DateTimeOffset AcquiredAtUtc,
    DateOnly StartDate,
    DateOnly EndDate,
    ResultAoiBounds? AoiBounds,
    string ElapsedTime,
    string ProcessingSummary,
    bool HasPreview)
{
    public static ResultReviewView Create(
        PurchaseOrder order,
        PersistedDataSelection selection,
        InvestigationResult result,
        bool hasPreview)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(selection);
        ArgumentNullException.ThrowIfNull(result);

        return new ResultReviewView(
            order.Investigation.State,
            result.SourceMode,
            order.SelectedOffer.Collection,
            result.SourceIdentifier,
            result.AcquiredAtUtc,
            selection.StartDate,
            selection.EndDate,
            ResultAoiBounds.TryCreate(selection),
            FormatElapsedTime(order.Investigation.AcquiringAtUtc, order.Investigation.TerminalAtUtc),
            result.ProcessingSummary,
            hasPreview);
    }

    private static string FormatElapsedTime(DateTimeOffset? acquiringAtUtc, DateTimeOffset? terminalAtUtc)
    {
        if (acquiringAtUtc is null || terminalAtUtc is null || terminalAtUtc < acquiringAtUtc)
        {
            return "Unavailable";
        }

        var elapsed = terminalAtUtc.Value - acquiringAtUtc.Value;
        return elapsed == TimeSpan.FromSeconds(1)
            ? "1 second"
            : $"{elapsed.TotalSeconds:0} seconds";
    }
}

public sealed record ResultAoiBounds(
    double MinimumLongitude,
    double MinimumLatitude,
    double MaximumLongitude,
    double MaximumLatitude)
{
    public static ResultAoiBounds? TryCreate(PersistedDataSelection selection)
    {
        ArgumentNullException.ThrowIfNull(selection);

        var envelope = selection.AreaOfInterest?.EnvelopeInternal;
        if (envelope is null ||
            !double.IsFinite(envelope.MinX) ||
            !double.IsFinite(envelope.MinY) ||
            !double.IsFinite(envelope.MaxX) ||
            !double.IsFinite(envelope.MaxY))
        {
            return null;
        }

        return new ResultAoiBounds(
            envelope.MinX,
            envelope.MinY,
            envelope.MaxX,
            envelope.MaxY);
    }
}
