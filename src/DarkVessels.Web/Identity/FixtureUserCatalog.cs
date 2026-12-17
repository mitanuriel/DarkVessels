using System.Text.Json;

namespace DarkVessels.Web.Identity;

public sealed class FixtureUserCatalog
{
    private const string ResourceName = "DarkVessels.Web.Fixtures.v1.users.json";

    private readonly JsonSerializerOptions _manifestOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public IReadOnlyList<FixtureIdentityUser> LoadUsers()
    {
        using var stream = typeof(FixtureUserCatalog).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded fixture resource '{ResourceName}' was not found.");
        var manifest = JsonSerializer.Deserialize<FixtureUserManifest>(stream, _manifestOptions)
            ?? throw new InvalidOperationException("The fixture-user manifest could not be read.");

        if (manifest.Users is null || manifest.Users.Count == 0)
        {
            throw new InvalidOperationException("The fixture-user manifest contains no users.");
        }

        return manifest.Users;
    }

    private sealed class FixtureUserManifest
    {
        public List<FixtureIdentityUser>? Users { get; init; }
    }
}

public sealed record FixtureIdentityUser(
    string Id,
    string OrganisationId,
    string Role,
    string DisplayName);
