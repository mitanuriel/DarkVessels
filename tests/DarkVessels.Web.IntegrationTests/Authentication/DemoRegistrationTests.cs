using System.Net;
using System.Text.RegularExpressions;
using DarkVessels.Domain.Access;
using DarkVessels.Web.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DarkVessels.Web.IntegrationTests.Authentication;

public sealed class DemoRegistrationTests(DarkVesselsWebFactory factory) : IClassFixture<DarkVesselsWebFactory>
{
    private const string DemoPassword = "Demo-registration-Password1!";

    [Fact]
    public async Task GetRegister_WhenFixtureDemoRegistrationIsEnabled_RendersOnlySafeRegistrationInputs()
    {
        using var client = CreateNoRedirectClient(factory);

        var response = await client.GetAsync("/account/register");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Create a demo account", html, StringComparison.Ordinal);
        Assert.Contains("name=\"Input.UserId\"", html, StringComparison.Ordinal);
        Assert.Contains("name=\"Input.DisplayName\"", html, StringComparison.Ordinal);
        Assert.Contains("name=\"Input.Password\"", html, StringComparison.Ordinal);
        Assert.Contains("name=\"Input.ConfirmPassword\"", html, StringComparison.Ordinal);
        Assert.Contains("name=\"Input.RememberMe\"", html, StringComparison.Ordinal);
        Assert.Contains("Keep me signed in on this device", html, StringComparison.Ordinal);
        Assert.DoesNotContain("name=\"Input.Role\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("name=\"Input.OrganisationId\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostRegister_WhenRememberMeIsSelected_PersistsTheAccountAndAuthenticationCookie()
    {
        const string userId = "persistent-demo-registration";
        using var registrationClient = CreateNoRedirectClient(factory);

        var registrationResponse = await RegisterAsync(
            registrationClient,
            userId,
            "Persistent demo buyer",
            DemoPassword,
            rememberMe: true);
        var authenticationCookie = Assert.Single(
            registrationResponse.Headers.GetValues("Set-Cookie"),
            value => value.Contains(".AspNetCore.Identity.Application=", StringComparison.Ordinal));

        Assert.Equal(HttpStatusCode.Redirect, registrationResponse.StatusCode);
        Assert.Contains("expires=", authenticationCookie, StringComparison.OrdinalIgnoreCase);

        using var laterClient = CreateNoRedirectClient(factory);
        var loginResponse = await SignInAsync(laterClient, userId, DemoPassword);
        var protectedPage = await laterClient.GetAsync("/selections/new");

        Assert.Equal(HttpStatusCode.Redirect, loginResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, protectedPage.StatusCode);
    }

    [Fact]
    public async Task PostRegister_WhenInputIsValid_PersistsBuyerInPrivateDemoOrganisationSignsInAndOpensSelectionMap()
    {
        const string userId = "demo-buyer-registration";
        const string displayName = "Demo buyer registration";
        using var client = CreateNoRedirectClient(factory);

        await using var countScope = factory.Services.CreateAsyncScope();
        var countUserManager = countScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var identityCountBeforeRegistration = await countUserManager.Users.CountAsync();

        var response = await RegisterAsync(client, userId, displayName, DemoPassword);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/selections/new", response.Headers.Location?.OriginalString);

        var selectionPage = await client.GetAsync("/selections/new");
        var selectionPageHtml = await selectionPage.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, selectionPage.StatusCode);
        Assert.Contains("id=\"selection-map\"", selectionPageHtml, StringComparison.Ordinal);
        Assert.Contains("id=\"site-navigation-my-orders\"", selectionPageHtml, StringComparison.Ordinal);
        Assert.DoesNotContain(displayName, selectionPageHtml, StringComparison.Ordinal);

        await using var scope = factory.Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByNameAsync(userId);

        Assert.NotNull(user);
        Assert.Equal(identityCountBeforeRegistration + 1, await userManager.Users.CountAsync());
        Assert.Equal(displayName, user.DisplayName);
        Assert.StartsWith("demo-org-", user.OrganisationId, StringComparison.Ordinal);
        Assert.NotEqual("org-alpha", user.OrganisationId);
        Assert.Equal(
            [nameof(PlatformRole.Buyer)],
            await userManager.GetRolesAsync(user));
    }

    [Fact]
    public async Task PostRegister_WhenClientSuppliesRoleOrOrganisationFields_IgnoresThemAndCreatesOnlyAnIsolatedBuyer()
    {
        const string userId = "tampered-demo-registration";
        using var client = CreateNoRedirectClient(factory);

        var token = await GetAntiForgeryTokenAsync(client, "/account/register");
        var response = await client.PostAsync(
            "/account/register",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.UserId"] = userId,
                ["Input.DisplayName"] = "Tampered demo buyer",
                ["Input.Password"] = DemoPassword,
                ["Input.ConfirmPassword"] = DemoPassword,
                ["Input.Role"] = nameof(PlatformRole.PlatformOperator),
                ["Input.OrganisationId"] = "org-alpha",
                ["__RequestVerificationToken"] = token
            }));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/selections/new", response.Headers.Location?.OriginalString);

        await using var scope = factory.Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByNameAsync(userId);

        Assert.NotNull(user);
        Assert.StartsWith("demo-org-", user.OrganisationId, StringComparison.Ordinal);
        Assert.NotEqual("org-alpha", user.OrganisationId);
        Assert.Equal([nameof(PlatformRole.Buyer)], await userManager.GetRolesAsync(user));
    }

    [Fact]
    public async Task PostRegister_WhenUserIdAlreadyExists_DoesNotCreateOrSignInAnotherAccount()
    {
        const string userId = "already-registered-demo";
        using var firstClient = CreateNoRedirectClient(factory);
        await RegisterAsync(firstClient, userId, "Original demo buyer", DemoPassword);

        using var duplicateClient = CreateNoRedirectClient(factory);
        var response = await RegisterAsync(duplicateClient, userId, "Duplicate demo buyer", DemoPassword);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("This user ID is already in use.", html, StringComparison.Ordinal);
        Assert.DoesNotContain(DemoPassword, html, StringComparison.Ordinal);

        var selectionResponse = await duplicateClient.GetAsync("/selections/new");
        Assert.Equal(HttpStatusCode.Redirect, selectionResponse.StatusCode);
        Assert.Equal("/account/login", selectionResponse.Headers.Location?.AbsolutePath, ignoreCase: true);

        await using var scope = factory.Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByNameAsync(userId);

        Assert.NotNull(user);
        Assert.Equal("Original demo buyer", user.DisplayName);
    }

    [Fact]
    public async Task PostRegister_WhenPasswordsDoNotMatch_CreatesNoAccountOrSession()
    {
        const string userId = "unmatched-demo-registration";
        using var client = CreateNoRedirectClient(factory);

        var token = await GetAntiForgeryTokenAsync(client, "/account/register");
        var response = await client.PostAsync(
            "/account/register",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.UserId"] = userId,
                ["Input.DisplayName"] = "Unmatched demo buyer",
                ["Input.Password"] = DemoPassword,
                ["Input.ConfirmPassword"] = "Different-demo-password1!",
                ["__RequestVerificationToken"] = token
            }));
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("The passwords do not match.", html, StringComparison.Ordinal);
        Assert.DoesNotContain(DemoPassword, html, StringComparison.Ordinal);
        Assert.DoesNotContain("Different-demo-password1!", html, StringComparison.Ordinal);

        await using var scope = factory.Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.Null(await userManager.FindByNameAsync(userId));

        var selectionResponse = await client.GetAsync("/selections/new");
        Assert.Equal(HttpStatusCode.Redirect, selectionResponse.StatusCode);
        Assert.Equal("/account/login", selectionResponse.Headers.Location?.AbsolutePath, ignoreCase: true);
    }

    [Fact]
    public async Task PostRegister_WhenUserIdIsMalformed_CreatesNoAccountOrSession()
    {
        const string malformedUserId = "malformed user id!";
        using var client = CreateNoRedirectClient(factory);

        var token = await GetAntiForgeryTokenAsync(client, "/account/register");
        var response = await client.PostAsync(
            "/account/register",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.UserId"] = malformedUserId,
                ["Input.DisplayName"] = "Malformed demo buyer",
                ["Input.Password"] = DemoPassword,
                ["Input.ConfirmPassword"] = DemoPassword,
                ["__RequestVerificationToken"] = token
            }));
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("User ID may use letters, numbers, dots, hyphens, and underscores only.", html, StringComparison.Ordinal);
        Assert.DoesNotContain(DemoPassword, html, StringComparison.Ordinal);

        await using var scope = factory.Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.Null(await userManager.FindByNameAsync(malformedUserId));

        var selectionResponse = await client.GetAsync("/selections/new");
        Assert.Equal(HttpStatusCode.Redirect, selectionResponse.StatusCode);
        Assert.Equal("/account/login", selectionResponse.Headers.Location?.AbsolutePath, ignoreCase: true);
    }

    [Fact]
    public async Task GetRegister_WhenDemoRegistrationIsDisabled_ReturnsSafeNotFound()
    {
        await using var disabledFactory = new RegistrationDisabledWebFactory();
        using var client = CreateNoRedirectClient(disabledFactory);

        var response = await client.GetAsync("/account/register");
        var html = await response.Content.ReadAsStringAsync();
        var homeResponse = await client.GetAsync("/");
        var homeHtml = await homeResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain("Create a demo account", html, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.OK, homeResponse.StatusCode);
        Assert.DoesNotContain("href=\"/account/register\"", homeHtml, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostRegister_WithoutAntiForgeryToken_IsRejectedBeforeAnIdentityIsCreated()
    {
        const string userId = "missing-antiforgery-registration";
        using var client = CreateNoRedirectClient(factory);

        var response = await client.PostAsync(
            "/account/register",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.UserId"] = userId,
                ["Input.DisplayName"] = "Missing antiforgery demo buyer",
                ["Input.Password"] = DemoPassword,
                ["Input.ConfirmPassword"] = DemoPassword
            }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        await using var scope = factory.Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.Null(await userManager.FindByNameAsync(userId));
    }

    [Fact]
    public async Task PostRegister_WhenAlreadyAuthenticated_DoesNotCreateAnotherAccount()
    {
        const string attemptedUserId = "should-not-be-created";
        using var client = CreateNoRedirectClient(factory);
        await SignInFixtureBuyerAsync(client);

        var token = await GetAntiForgeryTokenAsync(client, "/account/login");
        var response = await client.PostAsync(
            "/account/register",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.UserId"] = attemptedUserId,
                ["Input.DisplayName"] = "Attempted extra account",
                ["Input.Password"] = DemoPassword,
                ["Input.ConfirmPassword"] = DemoPassword,
                ["__RequestVerificationToken"] = token
            }));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        await using var scope = factory.Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.Null(await userManager.FindByNameAsync(attemptedUserId));
    }

    [Fact]
    public async Task PostRegister_WhenBuyerRoleIsUnavailable_CreatesNoIdentity()
    {
        const string userId = "buyer-role-unavailable";
        await using var noBuyerRoleFactory = new DarkVesselsWebFactory();
        await using (var scope = noBuyerRoleFactory.Services.CreateAsyncScope())
        {
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var buyerRole = await roleManager.FindByNameAsync(nameof(PlatformRole.Buyer));

            Assert.NotNull(buyerRole);
            Assert.True((await roleManager.DeleteAsync(buyerRole)).Succeeded);
        }

        using var client = CreateNoRedirectClient(noBuyerRoleFactory);
        var response = await RegisterAsync(client, userId, "Role unavailable demo buyer", DemoPassword);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("The demo account could not be created. Please try again.", html, StringComparison.Ordinal);

        await using var verificationScope = noBuyerRoleFactory.Services.CreateAsyncScope();
        var userManager = verificationScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.Null(await userManager.FindByNameAsync(userId));
    }

    [Fact]
    public async Task DemoRegistrationService_WhenPolicyIsDisabled_FailsWithoutWritingAnIdentity()
    {
        const string userId = "disabled-service-registration";
        await using var disabledFactory = new RegistrationDisabledWebFactory();
        await using var scope = disabledFactory.Services.CreateAsyncScope();
        var registrationService = scope.ServiceProvider.GetRequiredService<DemoAccountRegistrationService>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var result = await registrationService.RegisterAsync(
            new DemoAccountRegistrationRequest(userId, "Disabled service registration", DemoPassword));

        Assert.False(result.IsSuccessful);
        Assert.Null(result.User);
        Assert.Null(await userManager.FindByNameAsync(userId));
    }

    private static HttpClient CreateNoRedirectClient(WebApplicationFactory<Program> testFactory) =>
        testFactory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

    private static async Task<HttpResponseMessage> RegisterAsync(
        HttpClient client,
        string userId,
        string displayName,
        string password,
        bool rememberMe = false)
    {
        var token = await GetAntiForgeryTokenAsync(client, "/account/register");

        return await client.PostAsync(
            "/account/register",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.UserId"] = userId,
                ["Input.DisplayName"] = displayName,
                ["Input.Password"] = password,
                ["Input.ConfirmPassword"] = password,
                ["Input.RememberMe"] = rememberMe.ToString(),
                ["__RequestVerificationToken"] = token
            }));
    }

    internal static async Task<HttpResponseMessage> SignInAsync(
        HttpClient client,
        string userId,
        string password)
    {
        var token = await GetAntiForgeryTokenAsync(client, "/account/login");

        return await client.PostAsync(
            "/account/login",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.UserId"] = userId,
                ["Input.Password"] = password,
                ["__RequestVerificationToken"] = token
            }));
    }

    private static async Task<string> GetAntiForgeryTokenAsync(HttpClient client, string route)
    {
        var response = await client.GetAsync(route);
        var html = await response.Content.ReadAsStringAsync();
        var match = Regex.Match(
            html,
            "<input[^>]*name=\"__RequestVerificationToken\"[^>]*value=\"(?<token>[^\"]+)\"",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(match.Success, "Expected the registration form to include an anti-forgery token.");
        return WebUtility.HtmlDecode(match.Groups["token"].Value);
    }

    private async Task SignInFixtureBuyerAsync(HttpClient client)
    {
        var token = await GetAntiForgeryTokenAsync(client, "/account/login");
        var response = await client.PostAsync(
            "/account/login",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.UserId"] = "buyer-a",
                ["Input.Password"] = factory.FixturePassword,
                ["__RequestVerificationToken"] = token
            }));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private sealed class RegistrationDisabledWebFactory : DarkVesselsWebFactory
    {
        protected override IReadOnlyCollection<KeyValuePair<string, string?>> AdditionalConfiguration =>
        [
            new("DemoRegistration:Enabled", "false")
        ];
    }
}
