using Microsoft.AspNetCore.Identity;

namespace DarkVessels.Web.Identity;

public sealed class ApplicationUser : IdentityUser
{
    public string OrganisationId { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;
}
