using DarkVessels.Infrastructure.Selections;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DarkVessels.Web.IntegrationTests.Selections;

/// <summary>
/// Replaces only the durable-write boundary so HTTP tests can prove form and
/// identity behaviour without opening the opt-in PostGIS profile.
/// </summary>
public sealed class SelectionCreationWebFactory : Authentication.DarkVesselsWebFactory
{
    public RecordingSelectionCreationService CreationService { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IDataSelectionCreationService>();
            services.AddSingleton<IDataSelectionCreationService>(CreationService);
        });
    }
}

public sealed class RecordingSelectionCreationService : IDataSelectionCreationService
{
    private readonly List<SelectionCreationRequest> _requests = [];

    public IReadOnlyList<SelectionCreationRequest> Requests => _requests;

    public SelectionCreationResult Result { get; private set; } =
        SelectionCreationResult.Created(Guid.Parse("7e727775-24cb-49e6-9cf5-7e885c43d3e5"));

    public void Reset(SelectionCreationResult? result = null)
    {
        _requests.Clear();
        Result = result ?? SelectionCreationResult.Created(Guid.Parse("7e727775-24cb-49e6-9cf5-7e885c43d3e5"));
    }

    public Task<SelectionCreationResult> CreateAsync(
        SelectionCreationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        _requests.Add(request);
        return Task.FromResult(Result);
    }
}
