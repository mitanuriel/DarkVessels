using System.Security.Claims;
using DarkVessels.Domain.Access;
using DarkVessels.Web.Identity;

namespace DarkVessels.Web.IntegrationTests.Authentication;

public sealed class RequestingUserFactoryTests
{
    [Fact]
    public void Create_WhenAuthenticatedFixtureBuyerClaimsExist_ReturnsTheTrustedRequestingUser()
    {
        var principal = CreatePrincipal(
            userId: "buyer-a",
            organisationId: "org-alpha",
            role: PlatformRole.Buyer.ToString());

        var requestingUser = new RequestingUserFactory().Create(principal);

        Assert.Equal("buyer-a", requestingUser.UserId);
        Assert.Equal("org-alpha", requestingUser.OrganisationId);
        Assert.Equal(PlatformRole.Buyer, requestingUser.Role);
    }

    [Theory]
    [InlineData("analyst-a", "org-alpha", "MaritimeAnalyst", PlatformRole.MaritimeAnalyst)]
    [InlineData("operator-a", "org-platform", "PlatformOperator", PlatformRole.PlatformOperator)]
    public void Create_WhenAuthenticatedSupportedRoleClaimsExist_ReturnsTheMatchingTrustedRequestingUser(
        string userId,
        string organisationId,
        string roleClaim,
        PlatformRole expectedRole)
    {
        var principal = CreatePrincipal(userId, organisationId, roleClaim);

        var requestingUser = new RequestingUserFactory().Create(principal);

        Assert.Equal(userId, requestingUser.UserId);
        Assert.Equal(organisationId, requestingUser.OrganisationId);
        Assert.Equal(expectedRole, requestingUser.Role);
    }

    [Fact]
    public void Create_WhenIdentityIsNotAuthenticated_RejectsTheSessionContext()
    {
        var identity = CreateIdentity(
            authenticationType: null,
            new Claim(ClaimTypes.NameIdentifier, "buyer-a"),
            new Claim(DarkVesselsClaimTypes.OrganisationId, "org-alpha"),
            new Claim(ClaimTypes.Role, PlatformRole.Buyer.ToString()));

        var exception = Assert.Throws<UnauthorizedAccessException>(
            () => new RequestingUserFactory().Create(new ClaimsPrincipal(identity)));

        Assert.Equal("The authenticated session does not contain a valid DarkVessels identity.", exception.Message);
    }

    [Fact]
    public void Create_WhenRequiredUserIdClaimIsMissing_RejectsTheSessionContext()
    {
        var identity = CreateIdentity(
            authenticationType: "fixture",
            new Claim(DarkVesselsClaimTypes.OrganisationId, "org-alpha"),
            new Claim(ClaimTypes.Role, PlatformRole.Buyer.ToString()));

        var exception = Assert.Throws<UnauthorizedAccessException>(
            () => new RequestingUserFactory().Create(new ClaimsPrincipal(identity)));

        Assert.Equal("The authenticated session does not contain a valid DarkVessels identity.", exception.Message);
    }

    [Fact]
    public void Create_WhenAuthenticatedIdentityContainsDuplicateUserIdClaims_RejectsTheAmbiguousContext()
    {
        var identity = CreateIdentity(
            authenticationType: "fixture",
            new Claim(ClaimTypes.NameIdentifier, "buyer-a"),
            new Claim(ClaimTypes.NameIdentifier, "buyer-b"),
            new Claim(DarkVesselsClaimTypes.OrganisationId, "org-alpha"),
            new Claim(ClaimTypes.Role, PlatformRole.Buyer.ToString()));

        var exception = Assert.Throws<UnauthorizedAccessException>(
            () => new RequestingUserFactory().Create(new ClaimsPrincipal(identity)));

        Assert.Equal("The authenticated session does not contain a valid DarkVessels identity.", exception.Message);
    }

    [Fact]
    public void Create_WhenRequiredOrganisationClaimIsMissing_RejectsTheSessionContext()
    {
        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, "buyer-a"),
            new Claim(ClaimTypes.Role, PlatformRole.Buyer.ToString())
        ], authenticationType: "fixture");

        var exception = Assert.Throws<UnauthorizedAccessException>(
            () => new RequestingUserFactory().Create(new ClaimsPrincipal(identity)));

        Assert.Equal("The authenticated session does not contain a valid DarkVessels identity.", exception.Message);
    }

    [Fact]
    public void Create_WhenSessionContainsMoreThanOneRole_RejectsTheAmbiguousContext()
    {
        var principal = CreatePrincipal(
            userId: "buyer-a",
            organisationId: "org-alpha",
            role: PlatformRole.Buyer.ToString(),
            additionalRole: PlatformRole.MaritimeAnalyst.ToString());

        var exception = Assert.Throws<UnauthorizedAccessException>(
            () => new RequestingUserFactory().Create(principal));

        Assert.Equal("The authenticated session does not contain a valid DarkVessels identity.", exception.Message);
    }

    [Theory]
    [InlineData("buyer")]
    [InlineData("0")]
    [InlineData("Unknown")]
    public void Create_WhenRoleClaimIsNotACanonicalPlatformRole_RejectsTheSessionContext(string role)
    {
        var principal = CreatePrincipal("buyer-a", "org-alpha", role);

        var exception = Assert.Throws<UnauthorizedAccessException>(
            () => new RequestingUserFactory().Create(principal));

        Assert.Equal("The authenticated session does not contain a valid DarkVessels identity.", exception.Message);
    }

    [Fact]
    public void Create_WhenAuthenticatedIdentityContainsDuplicateOrganisationClaims_RejectsTheAmbiguousContext()
    {
        var identity = CreateIdentity(
            authenticationType: "fixture",
            new Claim(ClaimTypes.NameIdentifier, "buyer-a"),
            new Claim(DarkVesselsClaimTypes.OrganisationId, "org-alpha"),
            new Claim(DarkVesselsClaimTypes.OrganisationId, "org-beta"),
            new Claim(ClaimTypes.Role, PlatformRole.Buyer.ToString()));

        var exception = Assert.Throws<UnauthorizedAccessException>(
            () => new RequestingUserFactory().Create(new ClaimsPrincipal(identity)));

        Assert.Equal("The authenticated session does not contain a valid DarkVessels identity.", exception.Message);
    }

    [Fact]
    public void Create_WhenPrincipalContainsMultipleAuthenticatedIdentities_RejectsTheAmbiguousContext()
    {
        var buyerIdentity = CreateIdentity(
            authenticationType: "fixture",
            new Claim(ClaimTypes.NameIdentifier, "buyer-a"),
            new Claim(DarkVesselsClaimTypes.OrganisationId, "org-alpha"),
            new Claim(ClaimTypes.Role, PlatformRole.Buyer.ToString()));
        var analystIdentity = CreateIdentity(
            authenticationType: "fixture",
            new Claim(ClaimTypes.NameIdentifier, "analyst-a"),
            new Claim(DarkVesselsClaimTypes.OrganisationId, "org-alpha"),
            new Claim(ClaimTypes.Role, PlatformRole.MaritimeAnalyst.ToString()));

        var exception = Assert.Throws<UnauthorizedAccessException>(
            () => new RequestingUserFactory().Create(new ClaimsPrincipal([buyerIdentity, analystIdentity])));

        Assert.Equal("The authenticated session does not contain a valid DarkVessels identity.", exception.Message);
    }

    private static ClaimsPrincipal CreatePrincipal(
        string userId,
        string organisationId,
        string role,
        string? additionalRole = null)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId),
            new(DarkVesselsClaimTypes.OrganisationId, organisationId),
            new(ClaimTypes.Role, role)
        };

        if (additionalRole is not null)
        {
            claims.Add(new Claim(ClaimTypes.Role, additionalRole));
        }

        return new ClaimsPrincipal(CreateIdentity("fixture", claims.ToArray()));
    }

    private static ClaimsIdentity CreateIdentity(string? authenticationType, params Claim[] claims) =>
        new(claims, authenticationType);
}
