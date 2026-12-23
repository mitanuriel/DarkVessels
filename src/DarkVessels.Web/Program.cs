using DarkVessels.Web.Identity;
using DarkVessels.Web.Operations;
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
using DarkVessels.Infrastructure.Performance;
using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Infrastructure.Providers;
using DarkVessels.Infrastructure.Results;
using DarkVessels.Infrastructure.Reviews;
using DarkVessels.Infrastructure.Selections;
using DarkVessels.Infrastructure.Workers;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

if (args is ["--migrate-identity"])
{
    Environment.ExitCode = await IdentityMaintenance.RunAsync(
        Environment.GetEnvironmentVariable("ConnectionStrings__Identity"), Console.Error);
    return;
}

if (args is ["--create-account", var name, var organisation, var role] && Console.IsInputRedirected)
{
    Environment.ExitCode = await AccountProvisioning.RunAsync(
        Environment.GetEnvironmentVariable("ConnectionStrings__Identity"), name, organisation, role, Console.In, Console.Error);
    return;
}

if (args.Any(arg => arg is "--create-account" or "--migrate-identity"))
{
    await Console.Error.WriteLineAsync("Invalid maintenance arguments or missing private input.");
    Environment.ExitCode = 2;
    return;
}

var builder = WebApplication.CreateBuilder(args);
var deployed = DarkVessels.Web.DeploymentProfile.Configure(builder);

var identityConnectionString = builder.Configuration.GetConnectionString("Identity")
    ?? throw new InvalidOperationException("ConnectionStrings:Identity must be configured.");
var dataSelectionConnectionString = builder.Configuration.GetConnectionString("DarkVessels")
    ?? throw new InvalidOperationException("ConnectionStrings:DarkVessels must be configured.");
var identityDatabaseProvider = builder.Configuration["IdentityDatabase:Provider"] ?? "postgresql";
var persistentLoginPolicy = PersistentLoginPolicy.Create(
    builder.Configuration.GetValue<int?>("Authentication:PersistentLoginDays"));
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
var sourcePolicyMode = sourcePolicySection["Mode"];
var sourcePolicyLiveEnabled = sourcePolicySection.GetValue<bool?>("LiveEnabled")
    ?? throw new InvalidOperationException("SourcePolicy:LiveEnabled must be configured.");
var sourcePolicySnapshot = builder.Services.ConfigureCheckout(
    sourcePolicyMode,
    sourcePolicyLiveEnabled,
    builder.Configuration["Copernicus:ClientId"],
    builder.Configuration["Copernicus:ClientSecret"],
    builder.Configuration["Copernicus:PreviewRoot"],
    sourcePolicySection.GetValue<bool>("Sentinel2Enabled"));
var demoRegistrationPolicy = DemoRegistrationPolicy.Create(
    builder.Configuration.GetValue<bool>("DemoRegistration:Enabled"),
    builder.Configuration.GetValue<bool>("FixtureIdentity:SeedEnabled"),
    sourcePolicySnapshot);
var workerHeartbeatMaximumAgeSeconds = builder.Configuration.GetValue<int?>(
    "Readiness:WorkerHeartbeatMaximumAgeSeconds")
    ?? throw new InvalidOperationException("Readiness:WorkerHeartbeatMaximumAgeSeconds must be configured.");
var databaseProbeTimeoutSeconds = builder.Configuration.GetValue<int?>("Readiness:DatabaseProbeTimeoutSeconds")
    ?? throw new InvalidOperationException("Readiness:DatabaseProbeTimeoutSeconds must be configured.");
var workerHeartbeatPolicy = new WorkerHeartbeatPolicy(
    builder.Configuration["Worker:Name"]
        ?? throw new InvalidOperationException("Worker:Name must be configured."),
    TimeSpan.FromSeconds(workerHeartbeatMaximumAgeSeconds));
var databaseReadinessPolicy = new DatabaseReadinessPolicy(
    TimeSpan.FromSeconds(databaseProbeTimeoutSeconds));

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
    options.ExpireTimeSpan = persistentLoginPolicy.Lifetime;
    options.SlidingExpiration = true;
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = deployed ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
});
builder.Services.AddSingleton<FixtureUserCatalog>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddDataProtection();
builder.Services.AddScoped<FixtureIdentitySeeder>();
builder.Services.AddSingleton(demoRegistrationPolicy);
builder.Services.AddScoped<DemoAccountRegistrationService>();
builder.Services.AddScoped<IUserClaimsPrincipalFactory<ApplicationUser>, ApplicationUserClaimsPrincipalFactory>();
builder.Services.AddScoped<RequestingUserFactory>();
var selectionValidationPolicy = new SelectionValidationPolicy(
    new DateRangeLimit(maximumInclusiveDays),
    new AllowedCollections(sourcePolicySnapshot.Mode == "live"
        ? allowedCollectionIds.Where(new LiveCollections(sourcePolicySection.GetValue<bool>("Sentinel2Enabled")).Allows).ToArray()
        : allowedCollectionIds));
builder.Services.AddSingleton(selectionValidationPolicy);
builder.Services.AddSingleton(new AoiAreaLimit(maximumAoiAreaSquareKilometres));
builder.Services.AddSingleton(sourcePolicySnapshot);
builder.Services.AddSingleton(workerHeartbeatPolicy);
builder.Services.AddSingleton(databaseReadinessPolicy);
builder.Services.AddSingleton<GeoJsonPolygonInputParser>();
builder.Services.AddScoped<SelectionDraftValidator>();
builder.Services.AddSingleton(DataSelectionDbContextOptions.CreateForPostgres(dataSelectionConnectionString));
builder.Services.AddSingleton<IWorkerHeartbeatStore, WorkerHeartbeatStore>();
builder.Services
    .AddHealthChecks()
    .AddCheck<DatabaseReadinessHealthCheck>(
        "database",
        tags: ["ready"],
        timeout: databaseReadinessPolicy.ProbeTimeout)
    .AddCheck<WorkerHeartbeatHealthCheck>(
        "worker",
        tags: ["ready"],
        timeout: databaseReadinessPolicy.ProbeTimeout);
builder.Services.AddScoped<IDataSelectionReadService, DataSelectionReadService>();
var exactFixtureOfferCatalog = FixtureOfferCatalog.LoadEmbedded();
builder.Services.AddSingleton(exactFixtureOfferCatalog);
if (sourcePolicySnapshot.Mode == "live")
{
    builder.Services.AddSingleton<IDataSelectionOfferDiscoveryService, LiveOfferDiscoveryService>();
}
else
{
    builder.Services.AddSingleton<IDataSelectionOfferDiscoveryService>(
        new FixtureDemonstrationOfferDiscoveryService(
            exactFixtureOfferCatalog,
            selectionValidationPolicy.DateRangeLimit,
            selectionValidationPolicy.AllowedCollections));
}

builder.Services.AddSingleton<ICheckoutConfirmationEnvelopeProtector, CheckoutConfirmationEnvelopeProtector>();
builder.Services.AddScoped<ICheckoutConfirmationService>(serviceProvider => new CheckoutConfirmationService(
    serviceProvider.GetRequiredService<DbContextOptions<DataSelectionDbContext>>(),
    serviceProvider.GetRequiredService<IDataSelectionOfferDiscoveryService>(),
    Guid.NewGuid,
    serviceProvider.GetRequiredService<TimeProvider>()));
builder.Services.AddScoped<IPurchaseOrderReadService, PurchaseOrderReadService>();
builder.Services.AddScoped<IOperationalReviewService, OperationalReviewService>();
builder.Services.AddScoped<IPerformanceEvidenceReadService, PerformanceEvidenceReadService>();
builder.Services.AddSingleton<ISafeMessageCatalog>(FixtureSafeMessageCatalog.LoadEmbedded());
builder.Services.AddScoped<IOperationalRecordReadService, OperationalRecordReadService>();
builder.Services.AddSingleton<ResultPreviewReader>();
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

if (deployed)
{
    app.UseForwardedHeaders();
}

app.Use(async (context, next) =>
{
    var response = context.Response;
    response.Headers.XContentTypeOptions = "nosniff";
    response.OnStarting(() =>
    {
        if (response.ContentType?.StartsWith("text/html", StringComparison.OrdinalIgnoreCase) == true)
        {
            response.Headers.XFrameOptions = "DENY";
            response.Headers.ContentSecurityPolicy =
                "default-src 'self'; base-uri 'none'; object-src 'none'; frame-ancestors 'none'; form-action 'self'; " +
                "script-src 'self' https://cdn.jsdelivr.net/npm/leaflet@1.9.4/dist/leaflet.js; " +
                "style-src 'self' https://cdn.jsdelivr.net/npm/leaflet@1.9.4/dist/leaflet.css; " +
                "img-src 'self' data: https://tile.openstreetmap.org https://cdn.jsdelivr.net/npm/leaflet@1.9.4/dist/images/";
        }

        return Task.CompletedTask;
    });
    await next(context);
});

app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = static _ => false,
    ResponseWriter = SafeHealthResponseWriter.WriteAsync
}).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = registration => registration.Tags.Contains("ready", StringComparer.Ordinal),
    ResponseWriter = SafeHealthResponseWriter.WriteAsync,
    ResultStatusCodes = new Dictionary<HealthStatus, int>
    {
        [HealthStatus.Healthy] = StatusCodes.Status200OK,
        [HealthStatus.Degraded] = StatusCodes.Status503ServiceUnavailable,
        [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable
    }
}).AllowAnonymous();
app.MapRazorPages();

await app.RunAsync();

public partial class Program;
