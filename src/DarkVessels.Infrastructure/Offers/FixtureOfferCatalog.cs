using System.Globalization;
using System.Text.Json;
using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Offers;
using DarkVessels.Domain.Selections;
using DarkVessels.Infrastructure.Persistence;
using NetTopologySuite.Geometries;

namespace DarkVessels.Infrastructure.Offers;

/// <summary>
/// Discovers fixture catalogue offers only from an already-authorised persisted
/// selection. It has no network or live-provider dependency.
/// </summary>
public interface IDataSelectionOfferDiscoveryService
{
    FixtureOfferSearchResult Discover(PersistedDataSelection selection);
}

/// <summary>
/// Keeps the no-offer case distinct from a selection that does not map to a
/// trusted fixture case, without exposing that fixture case to a caller.
/// </summary>
public sealed record FixtureOfferSearchResult(
    bool MatchedFixtureCase,
    IReadOnlyList<FixtureOffer> Offers)
{
    public bool HasOffers => Offers.Count > 0;

    public static FixtureOfferSearchResult Unmatched { get; } = new(false, Array.Empty<FixtureOffer>());
}

/// <summary>
/// Loads the versioned fixture catalogue once and matches only the trusted
/// source-mode, AOI, date-range, and collection-set values of a selection.
/// Persisted selection IDs are deliberately not part of the matching contract.
/// </summary>
public sealed class FixtureOfferCatalog : IDataSelectionOfferDiscoveryService
{
    private const string FixtureSourceMode = "fixture";
    private const string ManifestResourceName = "DarkVessels.Infrastructure.Fixtures.v1.manifest.json";
    private const string SelectionsResourceName = "DarkVessels.Infrastructure.Fixtures.v1.selections.geojson";
    private const string OffersResourceName = "DarkVessels.Infrastructure.Fixtures.v1.offers.json";

    private readonly IReadOnlyList<FixtureSelectionCase> _selectionCases;
    private readonly FixtureOfferProvider _offerProvider;

    private FixtureOfferCatalog(
        IReadOnlyList<FixtureSelectionCase> selectionCases,
        FixtureOfferProvider offerProvider)
    {
        _selectionCases = selectionCases;
        _offerProvider = offerProvider;
    }

    public static FixtureOfferCatalog LoadEmbedded()
    {
        using var manifestStream = OpenEmbeddedFixture(ManifestResourceName);
        using var selectionsStream = OpenEmbeddedFixture(SelectionsResourceName);
        using var offersStream = OpenEmbeddedFixture(OffersResourceName);
        using var manifest = JsonDocument.Parse(manifestStream);
        using var selections = JsonDocument.Parse(selectionsStream);
        using var offers = JsonDocument.Parse(offersStream);

        if (RequiredPositiveInt(manifest.RootElement, "schemaVersion", "fixture manifest") != 1)
        {
            throw new InvalidOperationException("Only fixture manifest schema version 1 is supported.");
        }

        if (!string.Equals(
                RequiredString(manifest.RootElement, "defaultSourceMode", "fixture manifest"),
                FixtureSourceMode,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Fixture manifest must use default source mode '{FixtureSourceMode}'.");
        }

        var configuration = RequiredObject(manifest.RootElement, "configuration", "fixture manifest");
        var maximumOffersPerSelection = RequiredPositiveInt(
            configuration,
            "maxOffersPerSelection",
            "fixture manifest configuration");
        var dateRangeLimit = new DateRangeLimit(RequiredPositiveInt(
            configuration,
            "maxDateRangeDaysInclusive",
            "fixture manifest configuration"));
        var allowedCollections = new AllowedCollections(ReadRequiredStringArray(
            configuration,
            "allowedCollections",
            "fixture manifest configuration"));

        var selectionCases = LoadValidSelectionCases(
            selections.RootElement,
            allowedCollections,
            dateRangeLimit);
        var offerSets = LoadOfferSets(offers.RootElement, allowedCollections);
        EnsureOfferSetsExactlyCoverSelectionCases(selectionCases, offerSets);
        EnsureOfferCollectionsWereRequestedBySelectionCases(selectionCases, offerSets);
        EnsureSelectionCasesHaveUniqueSemanticInputs(selectionCases);

        return new FixtureOfferCatalog(
            Array.AsReadOnly(selectionCases.ToArray()),
            new FixtureOfferProvider(
                offerSets.SelectMany(offerSet => offerSet.Offers),
                maximumOffersPerSelection));
    }

    public FixtureOfferSearchResult Discover(PersistedDataSelection selection)
    {
        ArgumentNullException.ThrowIfNull(selection);

        if (!string.Equals(selection.SourceMode, FixtureSourceMode, StringComparison.Ordinal) ||
            selection.AreaOfInterest is null ||
            selection.AreaOfInterest.SRID != 4326 ||
            selection.AreaOfInterest.IsEmpty ||
            !selection.AreaOfInterest.IsValid)
        {
            return FixtureOfferSearchResult.Unmatched;
        }

        var fixtureCase = _selectionCases.SingleOrDefault(candidate => Matches(candidate, selection));
        return fixtureCase is null
            ? FixtureOfferSearchResult.Unmatched
            : new FixtureOfferSearchResult(
                MatchedFixtureCase: true,
                Offers: _offerProvider.FindOffersForFixtureCase(fixtureCase.Id));
    }

    private static Stream OpenEmbeddedFixture(string resourceName) =>
        typeof(FixtureOfferCatalog).Assembly.GetManifestResourceStream(resourceName)
        ?? throw new InvalidOperationException($"Embedded fixture resource '{resourceName}' was not found.");

    private static IReadOnlyList<FixtureSelectionCase> LoadValidSelectionCases(
        JsonElement root,
        AllowedCollections allowedCollections,
        DateRangeLimit dateRangeLimit)
    {
        if (!string.Equals(
                RequiredString(root, "type", "fixture selections"),
                "FeatureCollection",
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Fixture selections must use GeoJSON FeatureCollection.");
        }

        var features = RequiredArray(root, "features", "fixture selections");
        var cases = new List<FixtureSelectionCase>();
        var fixtureCaseIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var feature in features.EnumerateArray())
        {
            var context = "fixture selection";
            var fixtureCaseId = RequiredString(feature, "id", context);
            var properties = RequiredObject(feature, "properties", $"fixture selection '{fixtureCaseId}'");
            var expectedValidation = RequiredString(properties, "expectedValidation", $"fixture selection '{fixtureCaseId}' properties");
            if (!string.Equals(expectedValidation, "valid", StringComparison.Ordinal))
            {
                continue;
            }

            if (!fixtureCaseIds.Add(fixtureCaseId))
            {
                throw new InvalidOperationException($"Fixture selection case '{fixtureCaseId}' is duplicated.");
            }

            var requestedCollectionsResult = RequestedCollections.TryCreate(
                ReadRequiredStringArray(properties, "collections", $"fixture selection '{fixtureCaseId}' properties"),
                allowedCollections);
            if (!requestedCollectionsResult.IsValid)
            {
                throw new InvalidOperationException(
                    $"Fixture selection case '{fixtureCaseId}' contains invalid requested collections.");
            }

            var startDate = RequiredDateOnly(properties, "startDate", fixtureCaseId);
            var endDate = RequiredDateOnly(properties, "endDate", fixtureCaseId);
            var dateRangeResult = DateRange.TryCreate(startDate, endDate, dateRangeLimit);
            if (!dateRangeResult.IsValid)
            {
                throw new InvalidOperationException(
                    $"Fixture selection case '{fixtureCaseId}' contains an invalid date range.");
            }

            cases.Add(new FixtureSelectionCase(
                Id: fixtureCaseId,
                StartDate: dateRangeResult.Value!.Start,
                EndDate: dateRangeResult.Value.End,
                RequestedCollections: requestedCollectionsResult.Value!.Values,
                AreaOfInterest: RequiredWgs84Polygon(feature, fixtureCaseId)));
        }

        if (cases.Count == 0)
        {
            throw new InvalidOperationException("The fixture catalogue contains no valid selection cases.");
        }

        return cases;
    }

    private static IReadOnlyList<FixtureOfferSet> LoadOfferSets(
        JsonElement root,
        AllowedCollections allowedCollections)
    {
        var offerSetsElement = RequiredArray(root, "offerSets", "fixture offers");
        var offerSets = new List<FixtureOfferSet>();
        var fixtureCaseIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var offerSetElement in offerSetsElement.EnumerateArray())
        {
            var fixtureCaseId = RequiredString(offerSetElement, "selectionId", "fixture offer set");
            if (!fixtureCaseIds.Add(fixtureCaseId))
            {
                throw new InvalidOperationException($"Fixture offer set '{fixtureCaseId}' is duplicated.");
            }

            var offersElement = RequiredArray(offerSetElement, "offers", $"fixture offer set '{fixtureCaseId}'");
            var fixtureOffers = new List<FixtureOffer>();
            foreach (var offerElement in offersElement.EnumerateArray())
            {
                var offerContext = $"fixture offer in case '{fixtureCaseId}'";
                if (!string.Equals(
                        RequiredString(offerElement, "sourceMode", offerContext),
                        FixtureSourceMode,
                        StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                        $"{offerContext} must use source mode '{FixtureSourceMode}'.");
                }

                var collection = RequiredString(offerElement, "collection", offerContext);
                if (!allowedCollections.Contains(collection))
                {
                    throw new InvalidOperationException($"{offerContext} has an unsupported collection.");
                }

                fixtureOffers.Add(new FixtureOffer(
                    FixtureCaseId: fixtureCaseId,
                    OfferId: RequiredString(offerElement, "id", offerContext),
                    Collection: collection,
                    AcquiredAtUtc: RequiredUtcDateTimeOffset(offerElement, "acquiredAtUtc", offerContext),
                    SourceIdentifier: RequiredString(offerElement, "sourceIdentifier", offerContext),
                    SpatialContext: RequiredSpatialContext(offerElement, offerContext),
                    SimulatedQuote: RequiredSimulatedQuote(offerElement, offerContext),
                    FixtureOutcomeId: RequiredString(offerElement, "outcomeId", offerContext)));
            }

            offerSets.Add(new FixtureOfferSet(
                fixtureCaseId,
                Array.AsReadOnly(fixtureOffers.ToArray())));
        }

        return offerSets;
    }

    private static void EnsureOfferSetsExactlyCoverSelectionCases(
        IReadOnlyList<FixtureSelectionCase> selectionCases,
        IReadOnlyList<FixtureOfferSet> offerSets)
    {
        var selectionCaseIds = selectionCases.Select(item => item.Id).ToHashSet(StringComparer.Ordinal);
        var offerSetIds = offerSets.Select(item => item.FixtureCaseId).ToHashSet(StringComparer.Ordinal);
        if (!selectionCaseIds.SetEquals(offerSetIds))
        {
            throw new InvalidOperationException(
                "Fixture offer sets must map exactly to the valid fixture selection cases.");
        }
    }

    private static void EnsureSelectionCasesHaveUniqueSemanticInputs(IReadOnlyList<FixtureSelectionCase> selectionCases)
    {
        for (var leftIndex = 0; leftIndex < selectionCases.Count; leftIndex++)
        {
            for (var rightIndex = leftIndex + 1; rightIndex < selectionCases.Count; rightIndex++)
            {
                var left = selectionCases[leftIndex];
                var right = selectionCases[rightIndex];
                if (left.StartDate == right.StartDate &&
                    left.EndDate == right.EndDate &&
                    HasSameCollectionSet(left.RequestedCollections, right.RequestedCollections) &&
                    left.AreaOfInterest.EqualsTopologically(right.AreaOfInterest))
                {
                    throw new InvalidOperationException(
                        $"Fixture selection cases '{left.Id}' and '{right.Id}' have ambiguous semantic inputs.");
                }
            }
        }
    }

    private static void EnsureOfferCollectionsWereRequestedBySelectionCases(
        IReadOnlyList<FixtureSelectionCase> selectionCases,
        IReadOnlyList<FixtureOfferSet> offerSets)
    {
        var selectionCasesById = selectionCases.ToDictionary(item => item.Id, StringComparer.Ordinal);
        foreach (var offerSet in offerSets)
        {
            var selectionCase = selectionCasesById[offerSet.FixtureCaseId];
            if (offerSet.Offers.Any(offer => !selectionCase.RequestedCollections.Contains(offer.Collection, StringComparer.Ordinal)))
            {
                throw new InvalidOperationException(
                    $"Fixture offers for case '{offerSet.FixtureCaseId}' must use one of its requested collections.");
            }
        }
    }

    private static bool Matches(FixtureSelectionCase fixtureCase, PersistedDataSelection selection) =>
        fixtureCase.StartDate == selection.StartDate &&
        fixtureCase.EndDate == selection.EndDate &&
        HasSameCollectionSet(selection.RequestedCollections, fixtureCase.RequestedCollections) &&
        selection.AreaOfInterest.EqualsTopologically(fixtureCase.AreaOfInterest);

    private static bool HasSameCollectionSet(
        IReadOnlyList<string>? left,
        IReadOnlyList<string> right)
    {
        if (left is null || left.Count != right.Count)
        {
            return false;
        }

        var leftSet = new HashSet<string>(left, StringComparer.Ordinal);
        return leftSet.Count == left.Count && leftSet.SetEquals(right);
    }

    private static Polygon RequiredWgs84Polygon(JsonElement feature, string fixtureCaseId)
    {
        var geometry = RequiredObject(feature, "geometry", $"fixture selection '{fixtureCaseId}'");
        if (!string.Equals(RequiredString(geometry, "type", $"fixture selection '{fixtureCaseId}' geometry"), "Polygon", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Fixture selection case '{fixtureCaseId}' must contain a Polygon.");
        }

        var rings = RequiredArray(geometry, "coordinates", $"fixture selection '{fixtureCaseId}' geometry");
        if (rings.GetArrayLength() != 1)
        {
            throw new InvalidOperationException(
                $"Fixture selection case '{fixtureCaseId}' must contain exactly one exterior ring.");
        }

        var positions = rings[0]
            .EnumerateArray()
            .Select(position => ReadWgs84Position(position, fixtureCaseId))
            .ToArray();
        var polygonInput = Wgs84PolygonInput.TryCreate(positions);
        if (!polygonInput.IsValid)
        {
            throw new InvalidOperationException(
                $"Fixture selection case '{fixtureCaseId}' must contain a structurally valid WGS84 polygon.");
        }

        var polygon = new GeometryFactory(new PrecisionModel(), srid: 4326).CreatePolygon(
            polygonInput.Value!.Positions
                .Select(position => new Coordinate(position.Longitude, position.Latitude))
                .ToArray());
        if (polygon.IsEmpty || !polygon.IsValid)
        {
            throw new InvalidOperationException(
                $"Fixture selection case '{fixtureCaseId}' must contain a topologically valid polygon.");
        }

        return polygon;
    }

    private static Wgs84Position ReadWgs84Position(JsonElement position, string fixtureCaseId)
    {
        if (position.ValueKind != JsonValueKind.Array || position.GetArrayLength() != 2)
        {
            throw new InvalidOperationException(
                $"Fixture selection case '{fixtureCaseId}' must contain two-dimensional coordinates.");
        }

        return new Wgs84Position(
            Longitude: RequiredFiniteDouble(position[0], $"fixture selection case '{fixtureCaseId}' longitude"),
            Latitude: RequiredFiniteDouble(position[1], $"fixture selection case '{fixtureCaseId}' latitude"));
    }

    private static OfferSpatialContext RequiredSpatialContext(JsonElement offer, string context)
    {
        var spatialContext = RequiredObject(offer, "spatialContext", context);
        var boundingBox = RequiredArray(spatialContext, "bbox", $"{context} spatial context");
        if (boundingBox.GetArrayLength() != 4)
        {
            throw new InvalidOperationException($"{context} must contain a four-coordinate bounding box.");
        }

        return new OfferSpatialContext(
            MinimumLongitude: RequiredFiniteDouble(boundingBox[0], $"{context} minimum longitude"),
            MinimumLatitude: RequiredFiniteDouble(boundingBox[1], $"{context} minimum latitude"),
            MaximumLongitude: RequiredFiniteDouble(boundingBox[2], $"{context} maximum longitude"),
            MaximumLatitude: RequiredFiniteDouble(boundingBox[3], $"{context} maximum latitude"));
    }

    private static SimulatedQuote RequiredSimulatedQuote(JsonElement offer, string context)
    {
        var quote = RequiredObject(offer, "simulatedQuote", context);

        try
        {
            return new SimulatedQuote(
                Currency: RequiredString(quote, "currency", $"{context} simulated quote"),
                Amount: RequiredPositiveDecimal(quote, "amount", $"{context} simulated quote"),
                Label: RequiredString(quote, "label", $"{context} simulated quote"));
        }
        catch (ArgumentException exception)
        {
            throw new InvalidOperationException($"{context} contains an invalid simulated quote.", exception);
        }
    }

    private static JsonElement RequiredObject(JsonElement parent, string propertyName, string context)
    {
        var value = RequiredProperty(parent, propertyName, context);
        if (value.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidOperationException($"{context} property '{propertyName}' must be an object.");
        }

        return value;
    }

    private static JsonElement RequiredArray(JsonElement parent, string propertyName, string context)
    {
        var value = RequiredProperty(parent, propertyName, context);
        if (value.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException($"{context} property '{propertyName}' must be an array.");
        }

        return value;
    }

    private static JsonElement RequiredProperty(JsonElement parent, string propertyName, string context)
    {
        if (parent.ValueKind != JsonValueKind.Object || !parent.TryGetProperty(propertyName, out var value))
        {
            throw new InvalidOperationException($"{context} must contain property '{propertyName}'.");
        }

        return value;
    }

    private static string RequiredString(JsonElement parent, string propertyName, string context)
    {
        var value = RequiredProperty(parent, propertyName, context);
        if (value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(value.GetString()))
        {
            throw new InvalidOperationException($"{context} property '{propertyName}' must be a non-empty string.");
        }

        return value.GetString()!;
    }

    private static IReadOnlyList<string> ReadRequiredStringArray(
        JsonElement parent,
        string propertyName,
        string context)
    {
        var values = RequiredArray(parent, propertyName, context)
            .EnumerateArray()
            .Select(value =>
            {
                if (value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(value.GetString()))
                {
                    throw new InvalidOperationException(
                        $"{context} property '{propertyName}' must contain non-empty strings.");
                }

                return value.GetString()!;
            })
            .ToArray();

        if (values.Length == 0)
        {
            throw new InvalidOperationException($"{context} property '{propertyName}' must not be empty.");
        }

        return Array.AsReadOnly(values);
    }

    private static int RequiredPositiveInt(JsonElement parent, string propertyName, string context)
    {
        var value = RequiredProperty(parent, propertyName, context);
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var parsed) || parsed <= 0)
        {
            throw new InvalidOperationException($"{context} property '{propertyName}' must be a positive integer.");
        }

        return parsed;
    }

    private static decimal RequiredPositiveDecimal(JsonElement parent, string propertyName, string context)
    {
        var value = RequiredProperty(parent, propertyName, context);
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetDecimal(out var parsed) || parsed <= 0)
        {
            throw new InvalidOperationException($"{context} property '{propertyName}' must be a positive decimal.");
        }

        return parsed;
    }

    private static double RequiredFiniteDouble(JsonElement value, string context)
    {
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetDouble(out var parsed) || !double.IsFinite(parsed))
        {
            throw new InvalidOperationException($"{context} must be a finite number.");
        }

        return parsed;
    }

    private static DateOnly RequiredDateOnly(JsonElement parent, string propertyName, string fixtureCaseId)
    {
        var rawValue = RequiredString(parent, propertyName, $"fixture selection case '{fixtureCaseId}' properties");
        if (!DateOnly.TryParseExact(
                rawValue,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsed))
        {
            throw new InvalidOperationException(
                $"Fixture selection case '{fixtureCaseId}' property '{propertyName}' must use yyyy-MM-dd.");
        }

        return parsed;
    }

    private static DateTimeOffset RequiredUtcDateTimeOffset(JsonElement parent, string propertyName, string context)
    {
        var rawValue = RequiredString(parent, propertyName, context);
        if (!DateTimeOffset.TryParse(
                rawValue,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var parsed))
        {
            throw new InvalidOperationException($"{context} property '{propertyName}' must be a timestamp.");
        }

        return parsed;
    }

    private sealed record FixtureSelectionCase(
        string Id,
        DateOnly StartDate,
        DateOnly EndDate,
        IReadOnlyList<string> RequestedCollections,
        Polygon AreaOfInterest);

    private sealed record FixtureOfferSet(
        string FixtureCaseId,
        IReadOnlyList<FixtureOffer> Offers);
}
