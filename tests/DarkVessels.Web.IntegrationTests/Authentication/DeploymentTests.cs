using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DarkVessels.Web.IntegrationTests.Authentication;

public sealed class DeploymentTests
{
    private sealed class Factory(string proxy, bool seed = false, bool registration = false) : DarkVesselsWebFactory
    {
        protected override IReadOnlyCollection<KeyValuePair<string, string?>> AdditionalConfiguration =>
            new Dictionary<string, string?>
            {
                ["Deployment:Enabled"] = "true",
                ["Deployment:TrustedProxy"] = proxy,
                ["FixtureIdentity:SeedEnabled"] = seed.ToString(),
                ["DemoRegistration:Enabled"] = registration.ToString()
            };
    }

    [Theory]
    [InlineData("", false, false)]
    [InlineData("invalid", false, false)]
    [InlineData("192.0.2.2", true, false)]
    [InlineData("192.0.2.2", false, true)]
    [InlineData("192.0.2.2", true, true)]
    public void DeploymentRejectsMissingProxyAndFixtureAccounts(string proxy, bool seed, bool registration)
    {
        using var factory = new Factory(proxy, seed, registration);
        Assert.Throws<InvalidOperationException>(() => factory.CreateClient());
    }

    [Fact]
    public async Task OnlyConfiguredProxyCanForwardHttpsAndRegistrationIsClosed()
    {
        await using var factory = new Factory("192.0.2.2");
        var cookies = factory.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(IdentityConstants.ApplicationScheme);
        Assert.Equal(CookieSecurePolicy.Always, cookies.Cookie.SecurePolicy);
        foreach (var address in new[] { "192.0.2.2", "192.0.2.3", "127.0.0.1" })
        {
            var result = await factory.Server.SendAsync(context =>
            {
                context.Connection.RemoteIpAddress = IPAddress.Parse(address);
                context.Request.Headers["X-Forwarded-Proto"] = "https";
                context.Request.Host = new HostString("localhost");
                context.Request.Path = "/account/register";
                context.Request.Method = "GET";
            });
            Assert.Equal(address == "192.0.2.2" ? "https" : "http", result.Request.Scheme);
            Assert.Equal(StatusCodes.Status404NotFound, result.Response.StatusCode);
        }
    }
}
