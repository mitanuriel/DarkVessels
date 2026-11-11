using System.Text.Json;
using static DarkVessels.Infrastructure.Fixtures.FixtureContractJson;

namespace DarkVessels.Infrastructure.Operations;

/// <summary>
/// Resolves public-safe messages from the embedded fixture contract. Unknown
/// input fails closed to one fixed message and is never echoed back.
/// </summary>
public interface ISafeMessageCatalog
{
    SafeMessage ResolveUntrusted(string safeMessageCode);
}

/// <summary>
/// A public-safe message definition. It contains no raw diagnostic text,
/// configuration value, token, payload, exception, or source response.
/// </summary>
public sealed record SafeMessage(string Code, string Text);

public sealed class FixtureSafeMessageCatalog : ISafeMessageCatalog
{
    private const string ManifestResourceName = "DarkVessels.Infrastructure.Fixtures.v1.manifest.json";
    private const string SafeErrorsResourceName = "DarkVessels.Infrastructure.Fixtures.v1.safe-errors.json";
    private const string GenericFallbackCode = "diagnostic_details_unavailable";
    private readonly IReadOnlyDictionary<string, string> _messages;

    private FixtureSafeMessageCatalog(IReadOnlyDictionary<string, string> messages)
    {
        _messages = messages;
    }

    public static FixtureSafeMessageCatalog LoadEmbedded()
    {
        using var manifestStream = OpenEmbeddedResource(ManifestResourceName);
        using var safeErrorsStream = OpenEmbeddedResource(SafeErrorsResourceName);
        using var manifest = JsonDocument.Parse(manifestStream);
        using var safeErrors = JsonDocument.Parse(safeErrorsStream);

        EnsureV1FixtureManifest(manifest.RootElement, "safeErrors", "safe-errors.json", "safe-error");
        return new FixtureSafeMessageCatalog(ReadMessages(safeErrors.RootElement));
    }

    public SafeMessage ResolveUntrusted(string safeMessageCode)
    {
        if (!string.IsNullOrWhiteSpace(safeMessageCode) &&
            _messages.TryGetValue(safeMessageCode, out var knownText))
        {
            return new SafeMessage(safeMessageCode, knownText);
        }

        return new SafeMessage(GenericFallbackCode, _messages[GenericFallbackCode]);
    }

    private static IReadOnlyDictionary<string, string> ReadMessages(JsonElement root)
    {
        // The sentinel is deliberately validated but never returned, stored,
        // logged, or passed to an operational or user-visible projection.
        _ = RequiredString(root, "redactionSentinel", "safe-error contract");
        var messages = RequiredObject(root, "messages", "safe-error contract");
        var definitions = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var property in messages.EnumerateObject())
        {
            if (string.IsNullOrWhiteSpace(property.Name) ||
                property.Value.ValueKind != JsonValueKind.String ||
                string.IsNullOrWhiteSpace(property.Value.GetString()))
            {
                throw new InvalidOperationException("Safe-error messages require nonblank code and text values.");
            }

            if (!definitions.TryAdd(property.Name, property.Value.GetString()!))
            {
                throw new InvalidOperationException($"Safe-error message '{property.Name}' is duplicated.");
            }
        }

        if (!definitions.ContainsKey(GenericFallbackCode))
        {
            throw new InvalidOperationException(
                $"Safe-error messages require fallback code '{GenericFallbackCode}'.");
        }

        return definitions;
    }
}
