namespace DarkVessels.Domain.Access;

public sealed record RequestingUser
{
    public RequestingUser(string userId, string organisationId, PlatformRole role)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentException.ThrowIfNullOrWhiteSpace(organisationId);

        UserId = userId;
        OrganisationId = organisationId;
        Role = role;
    }

    public string UserId { get; }

    public string OrganisationId { get; }

    public PlatformRole Role { get; }
}
