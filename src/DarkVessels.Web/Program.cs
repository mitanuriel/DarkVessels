using DarkVessels.Web.Identity;
using DarkVessels.Infrastructure.Access;
using DarkVessels.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var identityConnectionString = builder.Configuration.GetConnectionString("Identity")
    ?? throw new InvalidOperationException("ConnectionStrings:Identity must be configured.");
var dataSelectionConnectionString = builder.Configuration.GetConnectionString("DarkVessels")
    ?? throw new InvalidOperationException("ConnectionStrings:DarkVessels must be configured.");
var identityDatabaseProvider = builder.Configuration["IdentityDatabase:Provider"] ?? "postgresql";

builder.Services.AddDbContext<ApplicationIdentityDbContext>(options =>
{
    switch (identityDatabaseProvider)
    {
        case "postgresql":
            options.UseNpgsql(identityConnectionString);
            break;
        case "sqlite":
            options.UseSqlite(identityConnectionString);
            break;
        default:
            throw new InvalidOperationException(
                $"Unsupported IdentityDatabase:Provider '{identityDatabaseProvider}'.");
    }
});
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options => options.SignIn.RequireConfirmedAccount = false)
    .AddEntityFrameworkStores<ApplicationIdentityDbContext>()
    .AddDefaultTokenProviders();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/account/login";
    options.AccessDeniedPath = "/account/access-denied";
});
builder.Services.AddSingleton<FixtureUserCatalog>();
builder.Services.AddScoped<FixtureIdentitySeeder>();
builder.Services.AddScoped<IUserClaimsPrincipalFactory<ApplicationUser>, ApplicationUserClaimsPrincipalFactory>();
builder.Services.AddScoped<RequestingUserFactory>();
builder.Services.AddSingleton(DataSelectionDbContextOptions.CreateForPostgres(dataSelectionConnectionString));
builder.Services.AddScoped<DataSelectionReadService>();
builder.Services.AddRazorPages();

var app = builder.Build();

if (builder.Configuration.GetValue<bool>("FixtureIdentity:SeedEnabled"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var fixtureSeeder = scope.ServiceProvider.GetRequiredService<FixtureIdentitySeeder>();
    await fixtureSeeder.SeedAsync();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();

app.Run();

public partial class Program;
