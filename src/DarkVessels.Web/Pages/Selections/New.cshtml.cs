using DarkVessels.Domain.Access;
using DarkVessels.Web.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace DarkVessels.Web.Pages.Selections;

[Authorize(Roles = nameof(PlatformRole.Buyer) + "," + nameof(PlatformRole.MaritimeAnalyst))]
public sealed class NewModel(RequestingUserFactory requestingUserFactory) : PageModel
{
    public string DisplayName =>
        User.FindFirstValue(DarkVesselsClaimTypes.DisplayName) ?? User.Identity?.Name ?? string.Empty;

    public string OrganisationId { get; private set; } = string.Empty;

    public string Role { get; private set; } = string.Empty;

    public IActionResult OnGet()
    {
        try
        {
            var requestingUser = requestingUserFactory.Create(User);
            OrganisationId = requestingUser.OrganisationId;
            Role = requestingUser.Role.ToString();
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }

        return Page();
    }
}
