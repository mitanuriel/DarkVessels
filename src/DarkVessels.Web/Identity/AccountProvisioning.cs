using DarkVessels.Domain.Access;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DarkVessels.Web.Identity;

public static class AccountProvisioning
{
    public static async Task<int> RunAsync(string? connection, string name, string organisation,
        string role, TextReader input, TextWriter errors)
    {
        try
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(connection);
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentException.ThrowIfNullOrWhiteSpace(organisation);
            if (name.Length > 80 || organisation.Length > 96 ||
                name.Trim() != name || organisation.Trim() != organisation ||
                !Enum.GetNames<PlatformRole>().Contains(role, StringComparer.Ordinal))
            {
                throw new ArgumentException("Invalid account attributes.");
            }

            var password = await input.ReadLineAsync();
            ArgumentException.ThrowIfNullOrWhiteSpace(password);

            var services = new ServiceCollection();
            services.AddLogging();
            services.AddDbContext<ApplicationIdentityDbContext>(options => options.UseNpgsql(connection));
            services.AddIdentityCore<ApplicationUser>(options => options.Password.RequiredLength = 15)
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationIdentityDbContext>();
            await using var provider = services.BuildServiceProvider();
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationIdentityDbContext>();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            await using var transaction = await db.Database.BeginTransactionAsync();
            if ((await db.Database.GetPendingMigrationsAsync()).Any())
            {
                throw new InvalidOperationException("Run Identity maintenance first.");
            }

            var user = new ApplicationUser { UserName = name, DisplayName = name, OrganisationId = organisation };
            RequireSuccess(await users.CreateAsync(user, password));
            if (!await roles.RoleExistsAsync(role))
            {
                RequireSuccess(await roles.CreateAsync(new IdentityRole(role)));
            }

            RequireSuccess(await users.AddToRoleAsync(user, role));
            await transaction.CommitAsync();
            return 0;
        }
        catch (Exception)
        {
            await errors.WriteLineAsync("Account provisioning failed.");
            return 1;
        }
    }

    private static void RequireSuccess(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException("Identity operation failed.");
        }
    }
}
