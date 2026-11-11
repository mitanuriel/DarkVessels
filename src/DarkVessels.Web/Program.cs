using DarkVessels.Web.Identity;
using DarkVessels.Web.Results;
using DarkVessels.Web.Selections;
using DarkVessels.Web.Checkout;
using DarkVessels.Domain.Selections;
using DarkVessels.Domain.Sources;
using DarkVessels.Infrastructure.Access;
using DarkVessels.Infrastructure.Checkout;
using DarkVessels.Infrastructure.Offers;
using DarkVessels.Infrastructure.Orders;
using DarkVessels.Infrastructure.Operations;
using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Infrastructure.Results;
using DarkVessels.Infrastructure.Selections;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var identityConnectionString = builder.Configuration.GetConnectionString("Identity")
    ?? throw new InvalidOperationException("ConnectionStrings:Identity must be configured.");
var dataSelectionConnectionString = builder.Configuration.GetConnectionString("DarkVessels")
    ?? throw new InvalidOperationException("ConnectionStrings:DarkVessels must be configured.");
var identityDatabaseProvider = builder.Configuration["IdentityDatabase:Provider"] ?? "postgresql";
var selectionValidationSection = builder.Configuration.GetSection("SelectionValidation");
var maximumInclusiveDays = selectionValidationSection.GetValue<int?>("MaximumInclusiveDays")
    ?? throw new InvalidOperationException("SelectionValidation:MaximumInclusiveDays must be configured.");
var allowedCollectionIds = selectionValidationSection
    .GetSection("AllowedCollections")
    .GetChildren()
    .Select(setting => setting.Value)
    .OfType<string>()
    .ToArray();
var maximumAoiAreaSquareKilometres = builder.Configuration.GetValue<double?>("RequestBounds:MaxAoiAreaKm2")
    ?? throw new InvalidOperationException("RequestBounds:MaxAoiAreaKm2 must be configured.");
var sourcePolicySection = builder.Configuration.GetSection("SourcePolicy");
var sourcePolicyLiveEnabled = sourcePolicySection.GetValue<bool?>("LiveEnabled")
    ?? throw new InvalidOperationException("SourcePolicy:LiveEnabled must be configured.");
var sourcePolicySnapshot = SourcePolicySnapshot.CreateFixtureOnly(
    sourcePolicySection["Mode"],
    sourcePolicyLiveEnabled);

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
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddDataProtection();
builder.Services.AddScoped<FixtureIdentitySeeder>();
builder.Services.AddScoped<IUserClaimsPrincipalFactory<ApplicationUser>, ApplicationUserClaimsPrincipalFactory>();
builder.Services.AddScoped<RequestingUserFactory>();
builder.Services.AddSingleton(new SelectionValidationPolicy(
    new DateRangeLimit(maximumInclusiveDays),
    new AllowedCollections(allowedCollectionIds)));
builder.Services.AddSingleton(new AoiAreaLimit(maximumAoiAreaSquareKilometres));
builder.Services.AddSingleton(sourcePolicySnapshot);
builder.Services.AddSingleton<GeoJsonPolygonInputParser>();
builder.Services.AddScoped<SelectionDraftValidator>();
builder.Services.AddSingleton(DataSelectionDbContextOptions.CreateForPostgres(dataSelectionConnectionString));
builder.Services.AddScoped<IDataSelectionReadService, DataSelectionReadService>();
builder.Services.AddSingleton<IDataSelectionOfferDiscoveryService>(FixtureOfferCatalog.LoadEmbedded());
builder.Services.AddSingleton<ICheckoutConfirmationEnvelopeProtector, CheckoutConfirmationEnvelopeProtector>();
builder.Services.AddScoped<ICheckoutConfirmationService>(serviceProvider => new CheckoutConfirmationService(
    serviceProvider.GetRequiredService<DbContextOptions<DataSelectionDbContext>>(),
    serviceProvider.GetRequiredService<IDataSelectionOfferDiscoveryService>(),
    Guid.NewGuid,
    serviceProvider.GetRequiredService<TimeProvider>()));
builder.Services.AddScoped<IPurchaseOrderReadService, PurchaseOrderReadService>();
builder.Services.AddSingleton<ISafeMessageCatalog>(FixtureSafeMessageCatalog.LoadEmbedded());
builder.Services.AddScoped<IOperationalRecordReadService, OperationalRecordReadService>();
builder.Services.AddSingleton<IResultPreviewProvider, FixtureResultPreviewProvider>();
builder.Services.AddSingleton<IFixtureResultMarkerCatalog>(FixtureResultMarkerCatalog.LoadEmbedded());
builder.Services.AddSingleton(new PostGisAoiValidator(dataSelectionConnectionString));
builder.Services.AddScoped<IDataSelectionCreationService, DataSelectionCreationService>();
builder.Services.AddSingleton<SelectionReviewAoiGeoJsonSerializer>();
builder.Services.AddRazorPages();

var app = builder.Build();

if (builder.Configuration.GetValue<bool>("FixtureIdentity:SeedEnabled"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var fixtureSeeder = scope.ServiceProvider.GetRequiredService<FixtureIdentitySeeder>();
    await fixtureSeeder.SeedAsync();
}

app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();

app.Run();

public partial class Program;
