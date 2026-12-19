using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace DarkVessels.Web;

public static class DeploymentProfile
{
    public static bool Configure(WebApplicationBuilder builder)
    {
        var config = builder.Configuration;
        if (!config.GetValue<bool>("Deployment:Enabled"))
        {
            return false;
        }

        if (config.GetValue<bool>("FixtureIdentity:SeedEnabled") ||
            config.GetValue<bool>("DemoRegistration:Enabled") ||
            config.GetValue<bool>("SourcePolicy:LiveEnabled") ||
            !string.Equals(config["SourcePolicy:Mode"], "Fixture", StringComparison.OrdinalIgnoreCase) ||
            !IPAddress.TryParse(config["Deployment:TrustedProxy"], out var proxy))
        {
            throw new InvalidOperationException("Deployment requires one trusted proxy, fixture data and no seeded accounts or registration.");
        }

        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = 1;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
            options.KnownProxies.Add(proxy);
        });
        builder.Services.AddAntiforgery(options => options.Cookie.SecurePolicy = CookieSecurePolicy.Always);
        return true;
    }
}
