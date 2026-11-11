using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace DarkVessels.Web.Operations;

public static class SafeHealthResponseWriter
{
    public static Task WriteAsync(HttpContext context, HealthReport report)
    {
        var components = report.Entries
            .OrderBy(entry => entry.Key, StringComparer.Ordinal)
            .ToDictionary(
                entry => entry.Key,
                entry => ToSafeComponentStatus(entry.Value.Status),
                StringComparer.Ordinal);
        var response = new SafeHealthResponse(ToSafeOverallStatus(report.Status), components);
        return context.Response.WriteAsJsonAsync(response, cancellationToken: context.RequestAborted);
    }

    private static string ToSafeOverallStatus(HealthStatus status) =>
        status == HealthStatus.Healthy ? "healthy" : "not_ready";

    private static string ToSafeComponentStatus(HealthStatus status) => status switch
    {
        HealthStatus.Healthy => "healthy",
        HealthStatus.Degraded => "degraded",
        _ => "unhealthy"
    };

    private sealed record SafeHealthResponse(
        string Status,
        IReadOnlyDictionary<string, string> Components);
}
