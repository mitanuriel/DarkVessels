using System.Globalization;
using System.Text.Json;
using static DarkVessels.Infrastructure.Fixtures.FixtureContractJson;

namespace DarkVessels.Infrastructure.Outcomes;

/// <summary>
/// Resolves only versioned, embedded fixture outcomes. It has no network,
/// filesystem, or live-provider dependency.
/// </summary>
public interface IFixtureOutcomeCatalog
{
    FixtureOutcome? Find(string? fixtureOutcomeId);
}

public enum FixtureOutcomeKind
{
    Succeeded,
    NoData,
    Failed
}

public sealed record FixtureOutcome(
    string Id,
    FixtureOutcomeKind Kind,
    string? SafeMessageCode,
    string? FailureCategory,
    FixtureSucceededResult? SuccessResult);

/// <summary>
/// Server-trusted success metadata from the fixture contract. The preview is
/// an opaque fixture reference, not a filesystem path.
/// </summary>
public sealed record FixtureSucceededResult(
    string ResultId,
    string PreviewReference,
    string ProcessingSummary,
    string MarkerSetId);

public sealed class FixtureOutcomeCatalog : IFixtureOutcomeCatalog
{
    private const string ManifestResourceName = "DarkVessels.Infrastructure.Fixtures.v1.manifest.json";
    private const string OutcomesResourceName = "DarkVessels.Infrastructure.Fixtures.v1.outcomes.json";
    private readonly IReadOnlyDictionary<string, FixtureOutcome> _outcomes;

    private FixtureOutcomeCatalog(IReadOnlyDictionary<string, FixtureOutcome> outcomes)
    {
        _outcomes = outcomes;
    }

    public static FixtureOutcomeCatalog LoadEmbedded()
    {
        using var manifestStream = OpenEmbeddedResource(ManifestResourceName);
        using var outcomesStream = OpenEmbeddedResource(OutcomesResourceName);
        using var manifest = JsonDocument.Parse(manifestStream);
        using var outcomes = JsonDocument.Parse(outcomesStream);

        EnsureV1FixtureManifest(manifest.RootElement, "outcomes", "outcomes.json", "outcome");
        var descriptors = ReadOutcomes(outcomes.RootElement);
        return new FixtureOutcomeCatalog(descriptors);
    }

    public FixtureOutcome? Find(string? fixtureOutcomeId)
    {
        if (string.IsNullOrWhiteSpace(fixtureOutcomeId))
        {
            return null;
        }

        return _outcomes.GetValueOrDefault(fixtureOutcomeId);
    }

    private static IReadOnlyDictionary<string, FixtureOutcome> ReadOutcomes(JsonElement root)
    {
        var outcomes = RequiredArray(root, "outcomes", "fixture outcomes");
        var descriptors = new Dictionary<string, FixtureOutcome>(StringComparer.Ordinal);

        foreach (var item in outcomes.EnumerateArray())
        {
            var id = RequiredString(item, "id", "fixture outcome");
            if (!descriptors.TryAdd(id, ReadOutcome(item, id)))
            {
                throw new InvalidOperationException($"Fixture outcome '{id}' is duplicated.");
            }
        }

        if (descriptors.Count == 0)
        {
            throw new InvalidOperationException("Fixture outcomes must contain at least one outcome.");
        }

        return descriptors;
    }

    private static FixtureOutcome ReadOutcome(JsonElement item, string id)
    {
        var context = $"fixture outcome '{id}'";
        return RequiredString(item, "kind", context) switch
        {
            "succeeded" => new FixtureOutcome(
                id,
                FixtureOutcomeKind.Succeeded,
                SafeMessageCode: null,
                FailureCategory: null,
                SuccessResult: ReadSucceededResult(item, context)),
            "no_data" => new FixtureOutcome(
                id,
                FixtureOutcomeKind.NoData,
                SafeMessageCode: RequiredString(item, "safeMessageCode", context),
                FailureCategory: null,
                SuccessResult: null),
            "failed" => new FixtureOutcome(
                id,
                FixtureOutcomeKind.Failed,
                SafeMessageCode: RequiredString(item, "safeMessageCode", context),
                FailureCategory: RequiredString(item, "failureCategory", context),
                SuccessResult: null),
            var unsupported => throw new InvalidOperationException(
                $"{context} has unsupported kind '{unsupported}'.")
        };
    }

    private static FixtureSucceededResult ReadSucceededResult(JsonElement item, string context)
    {
        var previewReference = RequiredString(item, "previewReference", context);
        if (!previewReference.StartsWith("fixture://", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"{context} must use an opaque fixture preview reference.");
        }

        // Validate the fixture descriptor for contract integrity, but do not
        // return its generic provenance. A fulfilled order must preserve the
        // specific immutable offer snapshot selected at checkout instead.
        ValidateSucceededProvenance(item, context);

        return new FixtureSucceededResult(
            ResultId: RequiredString(item, "resultId", context),
            PreviewReference: previewReference,
            ProcessingSummary: RequiredString(item, "processingSummary", context),
            MarkerSetId: RequiredString(item, "markerSetId", context));
    }

    private static void ValidateSucceededProvenance(JsonElement item, string context)
    {
        var provenance = RequiredObject(item, "provenance", context);
        var sourceMode = RequiredString(provenance, "sourceMode", $"{context} provenance");
        if (!string.Equals(sourceMode, FixtureSourceMode, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"{context} provenance must use source mode '{FixtureSourceMode}'.");
        }

        _ = RequiredString(provenance, "sourceIdentifier", $"{context} provenance");
        _ = RequiredUtcDateTimeOffset(provenance, "acquiredAtUtc", $"{context} provenance");
    }

    private static DateTimeOffset RequiredUtcDateTimeOffset(JsonElement parent, string propertyName, string context)
    {
        var text = RequiredString(parent, propertyName, context);
        if (!DateTimeOffset.TryParse(
                text,
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind,
                out var parsed) ||
            parsed.Offset != TimeSpan.Zero)
        {
            throw new InvalidOperationException($"{context} property '{propertyName}' must be a UTC ISO-8601 timestamp.");
        }

        return parsed;
    }
}
