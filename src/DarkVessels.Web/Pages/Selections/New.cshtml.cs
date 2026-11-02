using DarkVessels.Domain.Access;
using DarkVessels.Web.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace DarkVessels.Web.Pages.Selections;

[Authorize(Roles = nameof(PlatformRole.Buyer) + "," + nameof(PlatformRole.MaritimeAnalyst))]
public sealed class NewModel : PageModel
{
    public string DisplayName =>
        User.FindFirstValue(DarkVesselsClaimTypes.DisplayName) ?? User.Identity?.Name ?? string.Empty;

    public string OrganisationId =>
        User.FindFirstValue(DarkVesselsClaimTypes.OrganisationId) ?? string.Empty;

    public string Role => User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

    public void OnGet()
    {
    }
}
