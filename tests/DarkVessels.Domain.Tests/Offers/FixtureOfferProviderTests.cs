using DarkVessels.Domain.Offers;
using System.Text.Json;

namespace DarkVessels.Domain.Tests.Offers;

public sealed class FixtureOfferProviderTests
{
    [Fact]
    public void FindOffers_WhenSameFixtureSelectionIsRequested_ReturnsSameKnownOfferWithoutLiveProvider()
    {
        var provider = new FixtureOfferProvider(LoadFixtureOffers());

        var firstLookup = provider.FindOffers("selection-valid-s1");
        var secondLookup = provider.FindOffers("selection-valid-s1");

        Assert.Equal("offer-fixture-s1-001", Assert.Single(firstLookup).OfferId);
        Assert.Equal("offer-fixture-s1-001", Assert.Single(secondLookup).OfferId);
    }

    private static IReadOnlyList<FixtureOffer> LoadFixtureOffers()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "offers.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));

        return document.RootElement
            .GetProperty("offerSets")
            .EnumerateArray()
            .SelectMany(offerSet =>
            {
                var selectionId = offerSet.GetProperty("selectionId").GetString()!;

                return offerSet
                    .GetProperty("offers")
                    .EnumerateArray()
                    .Select(offer => new FixtureOffer(
                        SelectionId: selectionId,
                        OfferId: offer.GetProperty("id").GetString()!,
                        Collection: offer.GetProperty("collection").GetString()!,
                        AcquiredAtUtc: offer.GetProperty("acquiredAtUtc").GetDateTimeOffset(),
                        SourceIdentifier: offer.GetProperty("sourceIdentifier").GetString()!));
            })
            .ToArray();
    }
}
