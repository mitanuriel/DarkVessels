using DarkVessels.Domain.Access;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DarkVessels.Web.Identity;

/// <summary>
/// Creates an isolated, Buyer-only account for the fixture demonstration.
/// Roles and organisation identifiers are always server generated.
/// </summary>
public sealed class DemoAccountRegistrationService(
    DemoRegistrationPolicy demoRegistrationPolicy,
    ApplicationIdentityDbContext identityDatabase,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager)
{
    private const string DemoOrganisationPrefix = "demo-org-";

    public async Task<DemoAccountRegistrationResult> RegisterAsync(
        DemoAccountRegistrationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!demoRegistrationPolicy.IsEnabled)
        {
            return DemoAccountRegistrationResult.Failed([DemoRegistrationUnavailable()]);
        }

        var buyerRoleName = nameof(PlatformRole.Buyer);
        if (!await roleManager.RoleExistsAsync(buyerRoleName))
        {
            return DemoAccountRegistrationResult.Failed([BuyerRoleUnavailable()]);
        }

        var user = new ApplicationUser
        {
            UserName = request.UserId.Trim(),
            DisplayName = request.DisplayName.Trim(),
            OrganisationId = $"{DemoOrganisationPrefix}{Guid.NewGuid():N}"
        };

        await using var transaction = await identityDatabase.Database.BeginTransactionAsync(cancellationToken);
        var createResult = await userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            return DemoAccountRegistrationResult.Failed(createResult.Errors);
        }

        IdentityResult roleResult;
        try
        {
            roleResult = await userManager.AddToRoleAsync(user, buyerRoleName);
        }
        catch (InvalidOperationException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return DemoAccountRegistrationResult.Failed([BuyerRoleUnavailable()]);
        }

        if (!roleResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            return DemoAccountRegistrationResult.Failed(roleResult.Errors);
        }

        await transaction.CommitAsync(cancellationToken);
        return DemoAccountRegistrationResult.Succeeded(user);
    }

    private static IdentityError BuyerRoleUnavailable() => new()
    {
        Code = "DemoBuyerRoleUnavailable"
    };

    private static IdentityError DemoRegistrationUnavailable() => new()
    {
        Code = "DemoRegistrationUnavailable"
    };
}

public sealed record DemoAccountRegistrationRequest(
    string UserId,
    string DisplayName,
    string Password);

public sealed class DemoAccountRegistrationResult
{
    private DemoAccountRegistrationResult(ApplicationUser? user, IReadOnlyList<IdentityError> errors)
    {
        User = user;
        Errors = errors;
    }

    public ApplicationUser? User { get; }

    public IReadOnlyList<IdentityError> Errors { get; }

    public bool IsSuccessful => User is not null && Errors.Count == 0;

    public static DemoAccountRegistrationResult Succeeded(ApplicationUser user)
    {
        ArgumentNullException.ThrowIfNull(user);
        return new DemoAccountRegistrationResult(user, []);
    }

    public static DemoAccountRegistrationResult Failed(IEnumerable<IdentityError> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        return new DemoAccountRegistrationResult(null, errors.ToArray());
    }
}
