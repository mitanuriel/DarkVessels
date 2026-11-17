using DarkVessels.Domain.Access;
using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Investigations;
using DarkVessels.Infrastructure.Orders;
using DarkVessels.Infrastructure.Reviews;
using DarkVessels.Web.Identity;
using DarkVessels.Web.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DarkVessels.Web.Pages.Orders;

[Authorize(Roles = nameof(PlatformRole.MaritimeAnalyst))]
public sealed class OperationalReviewModel(
    RequestingUserFactory requestingUserFactory,
    IPurchaseOrderReadService purchaseOrderReadService,
    IOperationalReviewService operationalReviewService,
    IResultPreviewProvider resultPreviewProvider) : PageModel
{
    public PurchaseOrder? Order { get; private set; }

    public bool HasPreview { get; private set; }

    [BindProperty]
    public OperationalReviewInput Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(Guid orderId, CancellationToken cancellationToken)
    {
        return await TryLoadTerminalOrderAsync(orderId, cancellationToken)
            ? Page()
            : NotFound();
    }

    public async Task<IActionResult> OnPostAsync(Guid orderId, CancellationToken cancellationToken)
    {
        if (orderId == Guid.Empty)
        {
            return NotFound();
        }

        if (Input.Status is not { } status || !OperationalReviewStatusValues.IsDefined(status))
        {
            ModelState.AddModelError(
                $"{nameof(Input)}.{nameof(OperationalReviewInput.Status)}",
                "Choose whether the delivery is usable or requires follow-up.");
            return await TryLoadTerminalOrderAsync(orderId, cancellationToken)
                ? Page()
                : NotFound();
        }

        OperationalReviewRecordingResult result;
        try
        {
            result = await operationalReviewService.RecordAsync(
                orderId,
                requestingUserFactory.Create(User),
                status,
                cancellationToken);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }

        return result switch
        {
            OperationalReviewRecordingResult.Recorded => RedirectToPage(new { orderId }),
            OperationalReviewRecordingResult.AlreadyRecorded => await RenderAlreadyReviewedAsync(orderId, cancellationToken),
            _ => NotFound()
        };
    }

    private async Task<IActionResult> RenderAlreadyReviewedAsync(Guid orderId, CancellationToken cancellationToken)
    {
        ModelState.AddModelError(string.Empty, "An operational usability check has already been recorded for this order.");
        return await TryLoadTerminalOrderAsync(orderId, cancellationToken)
            ? Page()
            : NotFound();
    }

    private async Task<bool> TryLoadTerminalOrderAsync(Guid orderId, CancellationToken cancellationToken)
    {
        if (orderId == Guid.Empty)
        {
            return false;
        }

        try
        {
            Order = await purchaseOrderReadService.FindVisibleAsync(
                orderId,
                requestingUserFactory.Create(User),
                cancellationToken);
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }

        if (Order is null || !IsTerminal(Order.Investigation.State))
        {
            Order = null;
            return false;
        }

        HasPreview = Order.Investigation.Result is { } result &&
            resultPreviewProvider.Find(result.PreviewReference) is not null;
        return true;
    }

    private static bool IsTerminal(InvestigationState state) =>
        state is InvestigationState.Succeeded or InvestigationState.NoData or InvestigationState.Failed;
}

public sealed class OperationalReviewInput
{
    public OperationalReviewStatus? Status { get; set; }
}
