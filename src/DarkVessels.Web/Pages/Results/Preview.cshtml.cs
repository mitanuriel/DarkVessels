using DarkVessels.Domain.Access;
using DarkVessels.Domain.Investigations;
using DarkVessels.Infrastructure.Orders;
using DarkVessels.Web.Identity;
using DarkVessels.Web.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DarkVessels.Web.Pages.Results;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Authorize(Roles = nameof(PlatformRole.Buyer) + "," + nameof(PlatformRole.MaritimeAnalyst))]
public sealed class PreviewModel(
    RequestingUserFactory requestingUserFactory,
    IPurchaseOrderReadService purchaseOrderReadService,
    ResultPreviewReader previews) : PageModel
{
    public async Task<IActionResult> OnGetAsync(Guid orderId, bool download, CancellationToken cancellationToken)
    {
        if (orderId == Guid.Empty)
        {
            return NotFound();
        }

        try
        {
            var requester = requestingUserFactory.Create(User);
            var order = await purchaseOrderReadService.FindVisibleAsync(orderId, requester, cancellationToken);
            var result = order?.Investigation.State == InvestigationState.Succeeded
                ? order.Investigation.Result
                : null;
            if (result is null)
            {
                return NotFound();
            }

            var preview = await previews.ReadAsync(result, cancellationToken);
            if (preview is null || (download && result.SourceMode != "live"))
            {
                return NotFound();
            }

            Response.Headers.XContentTypeOptions = "nosniff";
            return download
                ? File(preview.Content, preview.ContentType, order!.SelectedOffer.Collection == "sentinel-2" ? "sentinel-2-true-colour.png" : "sentinel-1-preview.png")
                : File(preview.Content, preview.ContentType);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }
}
