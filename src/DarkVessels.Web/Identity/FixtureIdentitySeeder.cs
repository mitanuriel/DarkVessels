using DarkVessels.Domain.Access;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DarkVessels.Web.Identity;

public sealed class FixtureIdentitySeeder(
    ApplicationIdentityDbContext database,
    FixtureUserCatalog fixtureUserCatalog,
    IConfiguration configuration,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var password = configuration["FixtureIdentity:SeedPassword"];
        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("FixtureIdentity:SeedPassword must be configured when fixture seeding is enabled.");
        }

        await database.Database.EnsureCreatedAsync(cancellationToken);

        foreach (var role in Enum.GetValues<PlatformRole>())
        {
            await EnsureRoleAsync(role);
        }

        foreach (var fixtureUser in fixtureUserCatalog.LoadUsers())
        {
            await EnsureUserAsync(fixtureUser, password);
        }
    }

    private async Task EnsureRoleAsync(PlatformRole role)
    {
        var roleName = role.ToString();
        if (await roleManager.RoleExistsAsync(roleName))
        {
            return;
        }

        var createResult = await roleManager.CreateAsync(new IdentityRole(roleName));
        EnsureSucceeded(createResult, "create a fixture role");
    }

    private async Task EnsureUserAsync(FixtureIdentityUser fixtureUser, string password)
    {
        var user = await userManager.FindByIdAsync(fixtureUser.Id);
        if (user is null)
        {
            user = new ApplicationUser
            {
                Id = fixtureUser.Id,
                UserName = fixtureUser.Id,
                OrganisationId = fixtureUser.OrganisationId,
                DisplayName = fixtureUser.DisplayName
            };

            var createResult = await userManager.CreateAsync(user, password);
            EnsureSucceeded(createResult, "create a fixture user");
        }

        var roleName = ToPlatformRole(fixtureUser.Role).ToString();
        if (!await userManager.IsInRoleAsync(user, roleName))
        {
            var roleResult = await userManager.AddToRoleAsync(user, roleName);
            EnsureSucceeded(roleResult, "assign a fixture role");
        }
    }

    private static PlatformRole ToPlatformRole(string fixtureRole) => fixtureRole switch
    {
        "buyer" => PlatformRole.Buyer,
        "maritime-analyst" => PlatformRole.MaritimeAnalyst,
        "platform-operator" => PlatformRole.PlatformOperator,
        _ => throw new InvalidOperationException($"Unsupported fixture role '{fixtureRole}'.")
    };

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"Unable to {operation}: {string.Join(", ", result.Errors.Select(error => error.Code))}.");
        }
    }
}
