using DarkVessels.Domain.Access;
using DarkVessels.Infrastructure.Access;
using DarkVessels.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NetTopologySuite.Geometries;

namespace DarkVessels.Web.IntegrationTests.Selections;

public sealed class SelectionReviewWebFactory : Authentication.DarkVesselsWebFactory
{
    public RecordingSelectionReadService ReadService { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IDataSelectionReadService>();
            services.AddSingleton<IDataSelectionReadService>(ReadService);
        });
    }
}

public sealed class RecordingSelectionReadService : IDataSelectionReadService
{
    private static readonly Guid FixtureSelectionId = Guid.Parse("80a5e635-c25c-4ba5-9eb2-6db9f1e0f2a5");
    private readonly List<RequestingUser> _findRequesters = [];

    public IReadOnlyList<RequestingUser> FindRequesters => _findRequesters;

    public PersistedDataSelection Selection { get; private set; } = CreateFixtureSelection();

    public void Reset()
    {
        _findRequesters.Clear();
        Selection = CreateFixtureSelection();
    }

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
        _findRequesters.Add(requester);
        return Task.FromResult<PersistedDataSelection?>(
            selectionId == FixtureSelectionId ? Selection : null);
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
