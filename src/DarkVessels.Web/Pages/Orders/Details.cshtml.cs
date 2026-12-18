using DarkVessels.Domain.Access;
using DarkVessels.Domain.Checkout;
using DarkVessels.Infrastructure.Orders;
using DarkVessels.Web.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DarkVessels.Web.Pages.Orders;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Authorize(Roles = nameof(PlatformRole.Buyer) + "," + nameof(PlatformRole.MaritimeAnalyst))]
public sealed class DetailsModel(
    RequestingUserFactory requestingUserFactory,
    DarkVessels.Infrastructure.Access.IDataSelectionReadService selections,
    DarkVessels.Web.Results.ResultPreviewReader previews,
    IPurchaseOrderReadService purchaseOrderReadService) : PageModel
{
    public Selections.CheckoutAoiSummary? Area { get; private set; }

    public int? PreviewBytes { get; private set; }

    public PurchaseOrder? Order { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid orderId, CancellationToken cancellationToken)
    {
        if (orderId == Guid.Empty)
        {
            return NotFound();
        }

        try
        {
            var requester = requestingUserFactory.Create(User);
            Order = await purchaseOrderReadService.FindVisibleAsync(orderId, requester, cancellationToken);
            if (Order?.SelectedOffer.SourceMode == "live")
            {
                var selection = await selections.FindVisibleAsync(Order.SelectionId, requester, cancellationToken);
                Area = Selections.CheckoutAoiSummary.TryCreate(selection?.AreaOfInterest);
            }
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }

        if (Order?.Investigation.Result is { SourceMode: "live" } result)
        {
            PreviewBytes = (await previews.ReadAsync(result, cancellationToken))?.Content.Length;
        }

        return Order is null ? NotFound() : Page();
    }
}
