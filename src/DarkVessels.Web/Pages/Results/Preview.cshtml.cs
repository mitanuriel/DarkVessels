using DarkVessels.Domain.Access;
using DarkVessels.Domain.Investigations;
using DarkVessels.Infrastructure.Orders;
using DarkVessels.Web.Identity;
using DarkVessels.Web.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DarkVessels.Web.Pages.Results;

[Authorize(Roles = nameof(PlatformRole.Buyer) + "," + nameof(PlatformRole.MaritimeAnalyst))]
public sealed class PreviewModel(
    RequestingUserFactory requestingUserFactory,
    IPurchaseOrderReadService purchaseOrderReadService,
    IResultPreviewProvider resultPreviewProvider) : PageModel
{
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
            var result = order?.Investigation.State == InvestigationState.Succeeded
                ? order.Investigation.Result
                : null;
            if (result is null)
            {
                return NotFound();
            }

            var preview = resultPreviewProvider.Find(result.PreviewReference);
            return preview is null
                ? NotFound()
                : File(preview.Content, preview.ContentType);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }
}
