namespace DarkVessels.Infrastructure.Providers;

/// <summary>
/// Determines whether both server-side Copernicus credential values are
/// present without retaining, logging, serialising, or exposing either value.
/// </summary>
public static class CopernicusCredentialPresence
{
    public static bool IsComplete(string? clientId, string? clientSecret) =>
        !string.IsNullOrWhiteSpace(clientId) &&
        !string.IsNullOrWhiteSpace(clientSecret);
}
