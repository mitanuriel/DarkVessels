using System.Text.Json;

namespace DarkVessels.Infrastructure.Fixtures;

/// <summary>
/// Shared, fail-closed primitives for embedded v1 fixture contracts.
/// </summary>
internal static class FixtureContractJson
{
    internal const string FixtureSourceMode = "fixture";

    internal static Stream OpenEmbeddedResource(string resourceName) =>
        typeof(FixtureContractJson).Assembly.GetManifestResourceStream(resourceName)
        ?? throw new InvalidOperationException($"Embedded fixture resource '{resourceName}' was not found.");

    internal static void EnsureV1FixtureManifest(
        JsonElement manifest,
        string filePropertyName,
        string expectedFileName,
        string contractName)
    {
        if (RequiredPositiveInt(manifest, "schemaVersion", "fixture manifest") != 1)
        {
            throw new InvalidOperationException("Only fixture manifest schema version 1 is supported.");
        }

        if (!string.Equals(
                RequiredString(manifest, "defaultSourceMode", "fixture manifest"),
                FixtureSourceMode,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Fixture manifest must use default source mode '{FixtureSourceMode}'.");
        }

        var files = RequiredObject(manifest, "files", "fixture manifest");
        if (!string.Equals(
                RequiredString(files, filePropertyName, "fixture manifest files"),
                expectedFileName,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Fixture manifest must identify {expectedFileName} as its {contractName} contract.");
        }
    }

    internal static JsonElement RequiredObject(JsonElement parent, string propertyName, string context)
    {
        if (!parent.TryGetProperty(propertyName, out var value) || value.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidOperationException($"{context} requires object property '{propertyName}'.");
        }

        return value;
    }

    internal static JsonElement RequiredArray(JsonElement parent, string propertyName, string context)
    {
        if (!parent.TryGetProperty(propertyName, out var value) || value.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException($"{context} requires array property '{propertyName}'.");
        }

        return value;
    }

    internal static string RequiredString(JsonElement parent, string propertyName, string context)
    {
        if (!parent.TryGetProperty(propertyName, out var value) ||
            value.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(value.GetString()))
        {
            throw new InvalidOperationException($"{context} requires nonblank string property '{propertyName}'.");
        }

        return value.GetString()!;
    }

    internal static int RequiredPositiveInt(JsonElement parent, string propertyName, string context)
    {
        if (!parent.TryGetProperty(propertyName, out var value) ||
            value.ValueKind != JsonValueKind.Number ||
            !value.TryGetInt32(out var parsed) ||
            parsed <= 0)
        {
            throw new InvalidOperationException($"{context} requires positive integer property '{propertyName}'.");
        }

        return parsed;
    }

    internal static double RequiredFiniteDouble(JsonElement value, string context)
    {
        if (value.ValueKind != JsonValueKind.Number ||
            !value.TryGetDouble(out var parsed) ||
            !double.IsFinite(parsed))
        {
            throw new InvalidOperationException($"{context} must be a finite number.");
        }

        return parsed;
    }
}
