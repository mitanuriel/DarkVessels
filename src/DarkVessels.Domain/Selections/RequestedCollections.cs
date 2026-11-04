namespace DarkVessels.Domain.Selections;

public sealed class AllowedCollections
{
    private static readonly HashSet<string> SupportedCollectionIds = new(StringComparer.Ordinal)
    {
        "sentinel-1",
        "sentinel-2"
    };

    private readonly HashSet<string> _collectionIds;

    public AllowedCollections(IReadOnlyList<string> collectionIds)
    {
        ArgumentNullException.ThrowIfNull(collectionIds);

        if (collectionIds.Count == 0)
        {
            throw new ArgumentException(
                "At least one supported collection must be configured.",
                nameof(collectionIds));
        }

        if (collectionIds.Any(collectionId =>
                string.IsNullOrWhiteSpace(collectionId) ||
                !SupportedCollectionIds.Contains(collectionId)))
        {
            throw new ArgumentException(
                "Configured collections must be recognised supported collection IDs.",
                nameof(collectionIds));
        }

        _collectionIds = new HashSet<string>(collectionIds, StringComparer.Ordinal);
        if (_collectionIds.Count != collectionIds.Count)
        {
            throw new ArgumentException(
                "Configured collections must not contain duplicates.",
                nameof(collectionIds));
        }

        Values = Array.AsReadOnly(
            _collectionIds.OrderBy(collectionId => collectionId, StringComparer.Ordinal).ToArray());
    }

    public IReadOnlyList<string> Values { get; }

    public bool Contains(string collectionId) => _collectionIds.Contains(collectionId);
}

public sealed class RequestedCollections
{
    private RequestedCollections(IReadOnlyList<string> values)
    {
        Values = values;
    }

    public IReadOnlyList<string> Values { get; }

    public static RequestedCollectionsCreationResult TryCreate(
        IReadOnlyList<string>? collectionIds,
        AllowedCollections allowedCollections)
    {
        ArgumentNullException.ThrowIfNull(allowedCollections);

        if (collectionIds is null || collectionIds.Count == 0)
        {
            return Invalid("collections_required");
        }

        var selectedCollectionIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var collectionId in collectionIds)
        {
            if (string.IsNullOrWhiteSpace(collectionId) || !allowedCollections.Contains(collectionId))
            {
                return Invalid("collection_not_supported");
            }

            if (!selectedCollectionIds.Add(collectionId))
            {
                return Invalid("collection_duplicate");
            }
        }

        var canonicalValues = allowedCollections.Values
            .Where(selectedCollectionIds.Contains)
            .ToArray();

        return new(
            Value: new RequestedCollections(Array.AsReadOnly(canonicalValues)),
            Error: null);
    }

    private static RequestedCollectionsCreationResult Invalid(string code) =>
        new(
            Value: null,
            Error: new RequestedCollectionsValidationError(
                Field: "collections",
                Code: code));
}

public sealed record RequestedCollectionsCreationResult(
    RequestedCollections? Value,
    RequestedCollectionsValidationError? Error)
{
    public bool IsValid => Value is not null;
}

public sealed record RequestedCollectionsValidationError(string Field, string Code);
