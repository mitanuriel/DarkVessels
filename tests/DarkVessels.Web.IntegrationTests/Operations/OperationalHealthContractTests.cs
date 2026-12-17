using System.Net;
using System.Text.Json;
using DarkVessels.Web.IntegrationTests.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace DarkVessels.Web.IntegrationTests.Operations;

public sealed class OperationalHealthContractTests
{
    [Theory]
    [InlineData("/health/live", 200, HealthStatus.Unhealthy, HealthStatus.Unhealthy, "healthy")]
    [InlineData("/health/ready", 200, HealthStatus.Healthy, HealthStatus.Healthy, "healthy")]
    [InlineData("/health/ready", 503, HealthStatus.Healthy, HealthStatus.Degraded, "not_ready")]
    [InlineData("/health/ready", 503, HealthStatus.Unhealthy, HealthStatus.Unhealthy, "not_ready")]
    public async Task GetHealthProbe_MatchesCheckedInOpenApi(
        string path, int statusCode, HealthStatus databaseStatus, HealthStatus workerStatus, string publicStatus)
    {
        var contractPath = Path.Combine(AppContext.BaseDirectory, "Contracts", "operational-health.openapi.json");
        Assert.True(File.Exists(contractPath), "The checked-in operational OpenAPI contract was not copied to the test output.");
        using var contract = JsonDocument.Parse(await File.ReadAllTextAsync(contractPath));
        var root = contract.RootElement;
        Assert.Equal("3.0.3", root.GetProperty("openapi").GetString());
        var paths = root.GetProperty("paths");
        Assert.Equal(new[] { "/health/live", "/health/ready" }, PropertyNames(paths));
        Assert.False(root.TryGetProperty("security", out _));
        var pathItem = paths.GetProperty(path);
        Assert.Equal(new[] { "get" }, PropertyNames(pathItem));
        var get = pathItem.GetProperty("get");
        Assert.Empty(get.GetProperty("security").EnumerateArray());
        var responses = get.GetProperty("responses");
        Assert.Equal(path == "/health/live" ? new[] { "200" } : new[] { "200", "503" }, PropertyNames(responses));

        using var fixture = new DarkVesselsWebFactory();
        using var factory = fixture.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.PostConfigure<HealthCheckServiceOptions>(options =>
            {
                options.Registrations.Clear();
                options.Registrations.Add(new HealthCheckRegistration("database", new FixedCheck(databaseStatus), null, ["ready"]));
                options.Registrations.Add(new HealthCheckRegistration("worker", new FixedCheck(workerStatus), null, ["ready"]));
            })));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = false
        });
        using var response = await client.GetAsync(path);
        Assert.Equal((HttpStatusCode)statusCode, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var schemaRef = responses.GetProperty(statusCode.ToString(System.Globalization.CultureInfo.InvariantCulture))
            .GetProperty("content").GetProperty("application/json").GetProperty("schema").GetProperty("$ref").GetString();
        const string schemaPrefix = "#/components/schemas/";
        Assert.StartsWith(schemaPrefix, schemaRef);
        var schema = root.GetProperty("components").GetProperty("schemas").GetProperty(schemaRef![schemaPrefix.Length..]);
        AssertClosedSchema(schema, body.RootElement);

        Assert.Equal(publicStatus, body.RootElement.GetProperty("status").GetString());
        if (path == "/health/ready")
        {
            var components = body.RootElement.GetProperty("components");
            Assert.Equal(databaseStatus.ToString().ToLowerInvariant(), components.GetProperty("database").GetString());
            Assert.Equal(workerStatus.ToString().ToLowerInvariant(), components.GetProperty("worker").GetString());
        }
    }

    private static void AssertClosedSchema(JsonElement schema, JsonElement document)
    {
        var type = schema.GetProperty("type").GetString();
        if (type == "string")
        {
            Assert.Equal(JsonValueKind.String, document.ValueKind);
            var allowed = schema.GetProperty("enum").EnumerateArray().Select(value => value.GetString());
            Assert.Contains(document.GetString(), allowed);
            return;
        }

        Assert.Equal("object", type);
        Assert.Equal(JsonValueKind.Object, document.ValueKind);
        Assert.False(schema.GetProperty("additionalProperties").GetBoolean());
        var properties = schema.GetProperty("properties");
        var names = PropertyNames(properties);
        var required = schema.TryGetProperty("required", out var requiredItems)
            ? requiredItems.EnumerateArray().Select(item => item.GetString()).Order(StringComparer.Ordinal).ToArray()
            : [];
        Assert.Equal(names, required);
        Assert.Equal(names, PropertyNames(document));
        foreach (var property in properties.EnumerateObject())
        {
            AssertClosedSchema(property.Value, document.GetProperty(property.Name));
        }
    }

    private static string[] PropertyNames(JsonElement json) =>
        json.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal).ToArray();

    private sealed class FixedCheck(HealthStatus status) : IHealthCheck
    {
        public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
            Task.FromResult(new HealthCheckResult(status));
    }
}
