using DarkVessels.Domain.Access;
using DarkVessels.Domain.Checkout;
using DarkVessels.Web.Checkout;
using Microsoft.AspNetCore.DataProtection;

namespace DarkVessels.Web.IntegrationTests.Checkout;

public sealed class CheckoutConfirmationEnvelopeProtectorTests
{
    [Fact]
    public void TryUnprotect_WhenEnvelopeOrTrustedRequesterChanges_FailsClosed()
    {
        var envelopeProtector = new CheckoutConfirmationEnvelopeProtector(
            new EphemeralDataProtectionProvider());
        var buyerA = new RequestingUser("buyer-a", "org-alpha", PlatformRole.Buyer);
        var buyerB = new RequestingUser("buyer-b", "org-alpha", PlatformRole.Buyer);
        var confirmation = new CheckoutConfirmation(
            ConfirmationId: Guid.Parse("73a5a763-bd0e-4f07-8928-eb623c66a015"),
            SelectionId: Guid.Parse("80a5e635-c25c-4ba5-9eb2-6db9f1e0f2a5"),
            SelectedOfferId: "offer-fixture-s1-002");

        var envelope = envelopeProtector.Protect(confirmation, buyerA);

        var valid = envelopeProtector.TryUnprotect(envelope, buyerA, out var restored);
        var otherRequester = envelopeProtector.TryUnprotect(envelope, buyerB, out _);
        var tampered = envelopeProtector.TryUnprotect($"{envelope}x", buyerA, out _);

        Assert.True(valid);
        Assert.Equal(confirmation, restored);
        Assert.False(otherRequester);
        Assert.False(tampered);
    }
}
