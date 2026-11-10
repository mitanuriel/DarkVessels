using System.Security.Cryptography;
using System.Text.Json;
using DarkVessels.Domain.Access;
using DarkVessels.Domain.Checkout;
using Microsoft.AspNetCore.DataProtection;

namespace DarkVessels.Web.Checkout;

/// <summary>
/// Keeps the server-generated checkout confirmation bound to the currently
/// authenticated requester while it travels through one HTML form.
/// </summary>
public interface ICheckoutConfirmationEnvelopeProtector
{
    string Protect(CheckoutConfirmation confirmation, RequestingUser requester);

    bool TryUnprotect(
        string protectedEnvelope,
        RequestingUser requester,
        out CheckoutConfirmation confirmation);
}

public sealed class CheckoutConfirmationEnvelopeProtector : ICheckoutConfirmationEnvelopeProtector
{
    private const string Purpose = "DarkVessels.CheckoutConfirmationEnvelope.v1";
    private readonly IDataProtector _protector;

    public CheckoutConfirmationEnvelopeProtector(IDataProtectionProvider dataProtectionProvider)
    {
        ArgumentNullException.ThrowIfNull(dataProtectionProvider);
        _protector = dataProtectionProvider.CreateProtector(Purpose);
    }

    public string Protect(CheckoutConfirmation confirmation, RequestingUser requester)
    {
        ArgumentNullException.ThrowIfNull(confirmation);
        ArgumentNullException.ThrowIfNull(requester);

        var payload = new CheckoutConfirmationEnvelope(
            confirmation.ConfirmationId,
            confirmation.SelectionId,
            confirmation.SelectedOfferId,
            requester.UserId,
            requester.OrganisationId,
            requester.Role);

        return _protector.Protect(JsonSerializer.Serialize(payload));
    }

    public bool TryUnprotect(
        string protectedEnvelope,
        RequestingUser requester,
        out CheckoutConfirmation confirmation)
    {
        confirmation = null!;
        if (string.IsNullOrWhiteSpace(protectedEnvelope) || requester is null)
        {
            return false;
        }

        try
        {
            var payload = JsonSerializer.Deserialize<CheckoutConfirmationEnvelope>(
                _protector.Unprotect(protectedEnvelope));
            if (payload is null ||
                !string.Equals(payload.UserId, requester.UserId, StringComparison.Ordinal) ||
                !string.Equals(payload.OrganisationId, requester.OrganisationId, StringComparison.Ordinal) ||
                payload.Role != requester.Role)
            {
                return false;
            }

            confirmation = new CheckoutConfirmation(
                payload.ConfirmationId,
                payload.SelectionId,
                payload.SelectedOfferId);
            return true;
        }
        catch (Exception exception) when (exception is CryptographicException or JsonException or ArgumentException)
        {
            return false;
        }
    }

    private sealed record CheckoutConfirmationEnvelope(
        Guid ConfirmationId,
        Guid SelectionId,
        string SelectedOfferId,
        string UserId,
        string OrganisationId,
        PlatformRole Role);
}
