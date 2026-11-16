using System.Formats.Tar;
using System.Globalization;
using System.Text.Json;

namespace DarkVessels.Infrastructure.Providers;

internal abstract record CopernicusProcessArchiveOutcome;

internal sealed record CopernicusProcessArchiveSucceeded(byte[] Preview) :
    CopernicusProcessArchiveOutcome;

internal sealed record CopernicusProcessArchiveNoData : CopernicusProcessArchiveOutcome;

internal sealed record CopernicusProcessArchiveMalformed : CopernicusProcessArchiveOutcome;

/// <summary>
/// Reads only the two fixed Process API archive members needed by the preview
/// boundary. Archive paths, links, extra members, raw scene metadata, and
/// provider payloads never cross this parser.
/// </summary>
internal static class CopernicusProcessArchive
{
    private const string PreviewEntryName = "default.png";
    private const string MetadataEntryName = "userdata.json";
    private const int MaximumMetadataBytes = 16 * 1024;
    private const int MaximumSourceIdentifierLength = 256;

    public static CopernicusProcessArchiveOutcome Parse(
        byte[] archive,
        ProviderAcquisitionRequest request)
    {
        ArgumentNullException.ThrowIfNull(archive);
        ArgumentNullException.ThrowIfNull(request);

        try
        {
            byte[]? preview = null;
            byte[]? metadata = null;
            using var input = new MemoryStream(archive, writable: false);
            using var reader = new TarReader(input, leaveOpen: false);
            TarEntry? entry;
            while ((entry = reader.GetNextEntry(copyData: false)) is not null)
            {
                if (entry.EntryType is not (TarEntryType.RegularFile or TarEntryType.V7RegularFile) ||
                    entry.DataStream is null)
                {
                    return Malformed();
                }

                switch (entry.Name)
                {
                    case PreviewEntryName when preview is null:
                        preview = ReadEntry(entry, request.Bounds.MaximumPreviewBytes);
                        if (preview is null)
                        {
                            return Malformed();
                        }

                        break;

                    case MetadataEntryName when metadata is null:
                        metadata = ReadEntry(entry, MaximumMetadataBytes);
                        if (metadata is null)
                        {
                            return Malformed();
                        }

                        break;

                    default:
                        return Malformed();
                }
            }

            if (metadata is null ||
                !TryReadProducts(metadata, request, out var productCount, out var hasValidData))
            {
                return Malformed();
            }

            if (productCount == 0 && hasValidData)
            {
                return Malformed();
            }

            if (productCount == 0 || !hasValidData)
            {
                return new CopernicusProcessArchiveNoData();
            }

            return preview is null
                ? Malformed()
                : new CopernicusProcessArchiveSucceeded(preview);
        }
        catch (InvalidDataException)
        {
            return Malformed();
        }
        catch (IOException)
        {
            return Malformed();
        }
        catch (JsonException)
        {
            return Malformed();
        }
        catch (ArgumentException)
        {
            return Malformed();
        }
    }

    private static byte[]? ReadEntry(TarEntry entry, long maximumBytes)
    {
        if (entry.Length < 0 || entry.Length > maximumBytes)
        {
            return null;
        }

        using var output = new MemoryStream();
        entry.DataStream!.CopyTo(output);
        return output.Length <= maximumBytes
            ? output.ToArray()
            : null;
    }

    private static bool TryReadProducts(
        byte[] metadata,
        ProviderAcquisitionRequest request,
        out int productCount,
        out bool hasValidData)
    {
        productCount = 0;
        hasValidData = false;
        using var document = JsonDocument.Parse(metadata);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object ||
            !root.TryGetProperty("products", out var products) ||
            products.ValueKind != JsonValueKind.Array ||
            !root.TryGetProperty("hasValidData", out var hasValidDataElement) ||
            hasValidDataElement.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
        {
            return false;
        }

        hasValidData = hasValidDataElement.GetBoolean();

        var distinctSourceIdentifiers = new HashSet<string>(StringComparer.Ordinal);
        foreach (var product in products.EnumerateArray())
        {
            if (product.ValueKind != JsonValueKind.Object ||
                !product.TryGetProperty("sourceIdentifier", out var sourceIdentifierElement) ||
                sourceIdentifierElement.ValueKind != JsonValueKind.String ||
                !product.TryGetProperty("acquiredAtUtc", out var acquiredAtElement) ||
                acquiredAtElement.ValueKind != JsonValueKind.String)
            {
                return false;
            }

            var sourceIdentifier = sourceIdentifierElement.GetString();
            var acquiredAtText = acquiredAtElement.GetString();
            if (string.IsNullOrWhiteSpace(sourceIdentifier) ||
                sourceIdentifier.Length > MaximumSourceIdentifierLength ||
                !IsSafeSourceIdentifier(sourceIdentifier) ||
                !string.Equals(
                    sourceIdentifier,
                    request.Offer.SourceIdentifier,
                    StringComparison.Ordinal) ||
                string.IsNullOrWhiteSpace(acquiredAtText) ||
                !acquiredAtText.EndsWith('Z') ||
                !DateTimeOffset.TryParse(
                    acquiredAtText,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var acquiredAtUtc) ||
                acquiredAtUtc.Offset != TimeSpan.Zero ||
                acquiredAtUtc != request.Offer.AcquiredAtUtc)
            {
                return false;
            }

            var acquiredDate = DateOnly.FromDateTime(acquiredAtUtc.UtcDateTime);
            if (acquiredDate < request.DateRange.Start ||
                acquiredDate > request.DateRange.End)
            {
                return false;
            }

            distinctSourceIdentifiers.Add(sourceIdentifier);
            productCount++;
        }

        return productCount == 0 ||
            (distinctSourceIdentifiers.Count == 1 &&
             distinctSourceIdentifiers.Contains(request.Offer.SourceIdentifier));
    }

    private static bool IsSafeSourceIdentifier(string sourceIdentifier) =>
        sourceIdentifier.All(character =>
            char.IsAsciiLetterOrDigit(character) || character is '_' or '-' or '.');

    private static CopernicusProcessArchiveMalformed Malformed() => new();
}
