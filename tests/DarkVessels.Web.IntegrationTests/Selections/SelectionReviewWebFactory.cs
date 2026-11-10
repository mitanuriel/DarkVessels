using DarkVessels.Domain.Access;
using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Offers;
using DarkVessels.Infrastructure.Access;
using DarkVessels.Infrastructure.Offers;
using DarkVessels.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NetTopologySuite.Geometries;

namespace DarkVessels.Web.IntegrationTests.Selections;

public sealed class SelectionReviewWebFactory : Authentication.DarkVesselsWebFactory
{
    public List<string> CallSequence { get; } = [];

    public RecordingSelectionReadService ReadService { get; }

    public RecordingOfferDiscoveryService OfferDiscoveryService { get; }

    public SelectionReviewWebFactory()
    {
        ReadService = new RecordingSelectionReadService(CallSequence);
        OfferDiscoveryService = new RecordingOfferDiscoveryService(CallSequence);
    }

    public void ResetReviewServices()
    {
        CallSequence.Clear();
        ReadService.Reset();
        OfferDiscoveryService.Reset();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IDataSelectionReadService>();
            services.AddSingleton<IDataSelectionReadService>(ReadService);
            services.RemoveAll<IDataSelectionOfferDiscoveryService>();
            services.AddSingleton<IDataSelectionOfferDiscoveryService>(OfferDiscoveryService);
        });
    }
}

public sealed class RecordingSelectionReadService(List<string> callSequence) : IDataSelectionReadService
{
    private static readonly Guid FixtureSelectionId = Guid.Parse("80a5e635-c25c-4ba5-9eb2-6db9f1e0f2a5");
    private readonly List<RequestingUser> _findRequesters = [];
    private bool _returnsNoVisibleSelection;

    public IReadOnlyList<RequestingUser> FindRequesters => _findRequesters;

    public PersistedDataSelection Selection { get; private set; } = CreateFixtureSelection();

    public void Reset()
    {
        _findRequesters.Clear();
        _returnsNoVisibleSelection = false;
        Selection = CreateFixtureSelection();
    }

    public void ReturnNoVisibleSelection() => _returnsNoVisibleSelection = true;

    public void UseSelection(PersistedDataSelection selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        Selection = selection;
    }

    public Task<IReadOnlyList<PersistedDataSelection>> ListVisibleAsync(
        RequestingUser requester,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<PersistedDataSelection>>([Selection]);

    public Task<PersistedDataSelection?> FindVisibleAsync(
        Guid selectionId,
        RequestingUser requester,
        CancellationToken cancellationToken = default)
    {
        callSequence.Add("read");
        _findRequesters.Add(requester);
        return Task.FromResult<PersistedDataSelection?>(
            selectionId == FixtureSelectionId && !_returnsNoVisibleSelection ? Selection : null);
    }

    private static PersistedDataSelection CreateFixtureSelection() => new()
    {
        Id = FixtureSelectionId,
        OwnerUserId = "buyer-a",
        OrganisationId = "org-alpha",
        SourceMode = "fixture",
        StartDate = new DateOnly(2024, 9, 9),
        EndDate = new DateOnly(2024, 10, 9),
        RequestedCollections = ["sentinel-1", "sentinel-2"],
        AreaOfInterest = new GeometryFactory(new PrecisionModel(), srid: 4326).CreatePolygon(
        [
            new Coordinate(10, 56),
            new Coordinate(10.01, 56),
            new Coordinate(10.01, 56.01),
            new Coordinate(10, 56.01),
            new Coordinate(10, 56)
        ])
    };
}

public sealed class RecordingOfferDiscoveryService(List<string> callSequence) : IDataSelectionOfferDiscoveryService
{
    private readonly List<PersistedDataSelection> _discoveredSelections = [];

    public IReadOnlyList<PersistedDataSelection> DiscoveredSelections => _discoveredSelections;

    public FixtureOfferSearchResult Result { get; private set; } = CreateOffers();

    public void Reset()
    {
        _discoveredSelections.Clear();
        Result = CreateOffers();
    }

    public void UseNoOffers() => Result = new FixtureOfferSearchResult(
        MatchedFixtureCase: true,
        Offers: Array.Empty<FixtureOffer>());

    public void UseOfferSourceIdentifier(string sourceIdentifier)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceIdentifier);

        var offer = Result.Offers.Single();
        Result = new FixtureOfferSearchResult(
            MatchedFixtureCase: true,
            Offers: [offer with { SourceIdentifier = sourceIdentifier }]);
    }

    public FixtureOfferSearchResult Discover(PersistedDataSelection selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        callSequence.Add("discover");
        _discoveredSelections.Add(selection);
        return Result;
    }

    private static FixtureOfferSearchResult CreateOffers() => new(
        MatchedFixtureCase: true,
        Offers:
        [
            new FixtureOffer(
                FixtureCaseId: "selection-valid-both",
                OfferId: "offer-fixture-s1-002",
                Collection: "sentinel-1",
                AcquiredAtUtc: new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero),
                SourceIdentifier: "fixture-s1-dk-002",
                SpatialContext: new OfferSpatialContext(10.02, 56, 10.03, 56.01),
                SimulatedQuote: new SimulatedQuote(
                    Currency: "DKK",
                    Amount: 1250m,
                    Label: "Simulated quote — no payment is taken"),
                FixtureOutcomeId: "outcome-success-s1")
        ]);
}
