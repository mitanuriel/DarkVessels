using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DarkVessels.Web.IntegrationTests.Presentation;

public sealed class ResponseHeaderTests(Authentication.DarkVesselsWebFactory factory)
    : IClassFixture<Authentication.DarkVesselsWebFactory>
{
    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    [InlineData("/")]
    [InlineData("/account/login")]
    [InlineData("/account/register")]
    public async Task AnonymousResponses_PreventMimeSniffing(string path)
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using var response = await client.GetAsync(path);
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/account/login")]
    [InlineData("/account/register")]
    public async Task PublicPages_RestrictFramingFormsAndExecutableSources(string path)
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("DENY", Assert.Single(response.Headers.GetValues("X-Frame-Options")));
        var policy = Assert.Single(response.Headers.GetValues("Content-Security-Policy"));
        var directives = policy.Split(';', StringSplitOptions.TrimEntries);
        Assert.Contains("default-src 'self'", directives);
        Assert.Contains("frame-ancestors 'none'", directives);
        Assert.Contains("base-uri 'none'", directives);
        Assert.Contains("object-src 'none'", directives);
        Assert.Contains("form-action 'self'", directives);
        Assert.Contains("script-src 'self' https://cdn.jsdelivr.net/npm/leaflet@1.9.4/dist/leaflet.js", directives);
        Assert.Contains("style-src 'self' https://cdn.jsdelivr.net/npm/leaflet@1.9.4/dist/leaflet.css", directives);
        Assert.Contains("https://tile.openstreetmap.org", policy, StringComparison.Ordinal);
        Assert.DoesNotContain("unsafe-", policy, StringComparison.Ordinal);
    }
}
