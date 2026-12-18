using DarkVessels.Domain.Sources;
using Microsoft.Extensions.DependencyInjection;

namespace DarkVessels.Infrastructure.Providers;

public static class LiveCheckoutComposition
{
    public static SourcePolicySnapshot ConfigureCheckout(
        this IServiceCollection services,
        string? mode,
        bool enabled,
        string? clientId,
        string? clientSecret,
        string? previewRoot)
    {
        var policy = LiveProviderPolicy.Create(mode, enabled,
            CopernicusCredentialPresence.IsComplete(clientId, clientSecret));
        services.AddSingleton(policy);
        if (!policy.CanContactProvider)
        {
            return SourcePolicySnapshot.CreateFixtureOnly(mode, enabled);
        }

        if (string.IsNullOrWhiteSpace(previewRoot) || !Path.IsPathFullyQualified(previewRoot) ||
            Path.GetFullPath(previewRoot).Split(Path.DirectorySeparatorChar)
                .Contains("wwwroot", StringComparer.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Live checkout requires a private absolute preview directory.", nameof(previewRoot));
        }

        services.AddSingleton<IProviderPreviewStore>(_ =>
            new FileSystemProviderPreviewStore(Path.Combine(previewRoot, "darkvessels-previews")));
        services.AddSingleton(new ProviderRequestBounds(
            5, TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(90), 256, 256, 2 * 1024 * 1024));
        services.AddSingleton(_ => new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            Timeout = Timeout.InfiniteTimeSpan
        });
        services.AddSingleton<IInvestigationDataProvider>(provider => new GuardedLiveDataProvider(policy,
            () => new CopernicusDataProvider(
                provider.GetRequiredService<HttpClient>(), clientId!, clientSecret!,
                provider.GetRequiredService<TimeProvider>(), provider.GetRequiredService<IProviderPreviewStore>())));
        return SourcePolicySnapshot.CreateLive();
    }
}
