using System.Security.Claims;
using DarkVessels.Domain.Access;

namespace DarkVessels.Web.Identity;

public sealed class RequestingUserFactory
{
    private const string InvalidIdentityMessage =
        "The authenticated session does not contain a valid DarkVessels identity.";

    public RequestingUser Create(ClaimsPrincipal principal)
    {
        ArgumentNullException.ThrowIfNull(principal);

        var authenticatedIdentities = principal.Identities
            .Where(identity => identity.IsAuthenticated)
            .ToArray();

        if (authenticatedIdentities.Length != 1)
        {
            throw InvalidIdentity();
        }

        var identity = authenticatedIdentities[0];
        var userId = GetSingleNonBlankClaimValue(identity, ClaimTypes.NameIdentifier);
        var organisationId = GetSingleNonBlankClaimValue(identity, DarkVesselsClaimTypes.OrganisationId);
        var roleClaim = GetSingleNonBlankClaimValue(identity, ClaimTypes.Role);

        if (userId is null || organisationId is null || !TryGetPlatformRole(roleClaim, out var role))
        {
            throw InvalidIdentity();
        }

        return new RequestingUser(userId, organisationId, role);
    }

    private static string? GetSingleNonBlankClaimValue(ClaimsIdentity identity, string claimType)
    {
        var matchingClaims = identity.FindAll(claimType).ToArray();

        return matchingClaims.Length == 1 && !string.IsNullOrWhiteSpace(matchingClaims[0].Value)
            ? matchingClaims[0].Value
            : null;
    }

    private static bool TryGetPlatformRole(string? roleClaim, out PlatformRole role)
    {
        if (roleClaim is not null &&
            Enum.TryParse(roleClaim, ignoreCase: false, out role) &&
            Enum.IsDefined(role) &&
            string.Equals(roleClaim, role.ToString(), StringComparison.Ordinal))
        {
            return true;
        }

        role = default;
        return false;
    }

    private static UnauthorizedAccessException InvalidIdentity() =>
        new(InvalidIdentityMessage);
}
