using System.Net;
using Allure.NUnit;
using Allure.NUnit.Attributes;
using Framework.Api;
using Framework.Configuration;
using Framework.TestData;

namespace Tests.Api.Auth;

[AllureNUnit]
[AllureFeature("Auth")]
public class AuthApiTests
{
    [Test]
    public async Task Login_WithSeededCustomer_ReturnsToken()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        var customer = SeededAccounts.Customer;

        var response = await api.Auth.LoginAsync(customer.Email, customer.Password);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(response.Body, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(response.Body!.Token, Is.Not.Empty);
            Assert.That(response.Body.User.Email, Is.EqualTo(customer.Email));
            Assert.That(response.Body.User.Role, Is.EqualTo(customer.Role));
        });
    }

    [Test]
    public async Task Login_WithWrongPassword_ReturnsUnauthorized()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        // Wrong passwords count toward lockout, so they are only ever sent for a Throwaway user.
        var user = await ThrowawayUser.CreateAsync(api);

        var response = await api.Auth.LoginAsync(user.Email, user.Password + "x");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(response.Problem?.Detail, Is.EqualTo("Invalid email or password."));
    }

    [Test]
    public async Task Login_WithLockedSeededAccount_ReturnsLocked()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        var locked = SeededAccounts.Locked;

        var response = await api.Auth.LoginAsync(locked.Email, locked.Password);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Locked));
        Assert.That(response.Body, Is.Null);
    }

    [Test]
    public async Task Login_AfterFiveWrongPasswords_ReturnsLockedEvenWithRightPassword()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        // Locks the account it uses, so it must be a Throwaway user, never a Seeded account.
        var user = await ThrowawayUser.CreateAsync(api);
        var wrongPassword = user.Password + "x";

        for (var attempt = 1; attempt <= 4; attempt++)
        {
            var refused = await api.Auth.LoginAsync(user.Email, wrongPassword);
            Assert.That(refused.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized), $"Wrong password {attempt} of 5");
        }

        var fifthWrong = await api.Auth.LoginAsync(user.Email, wrongPassword);
        var rightPassword = await api.Auth.LoginAsync(user.Email, user.Password);

        Assert.Multiple(() =>
        {
            Assert.That(fifthWrong.StatusCode, Is.EqualTo(HttpStatusCode.Locked), "Wrong password 5 of 5");
            Assert.That(rightPassword.StatusCode, Is.EqualTo(HttpStatusCode.Locked), "Right password after the lockout");
            Assert.That(rightPassword.Body, Is.Null);
        });
    }

    [Test]
    public async Task Login_WithMissingEmailAndPassword_ReturnsValidationErrors()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);

        var response = await api.Auth.LoginAsync(email: "", password: null);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(response.Problem?.Errors, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(response.Problem!.Errors!["email"], Is.EqualTo(new[] { "Email is required." }));
            Assert.That(response.Problem.Errors["password"], Is.EqualTo(new[] { "Password is required." }));
        });
    }

    [Test]
    public async Task Register_WithInvalidEmailAndWeakPassword_ReturnsValidationErrors()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);

        var response = await api.Auth.RegisterAsync(email: "not-an-email", password: "short", fullName: "");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(response.Problem?.Errors, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(response.Problem!.Errors!["email"], Is.EqualTo(new[] { "Email is not a valid email address." }));
            Assert.That(response.Problem.Errors["password"], Does.Contain("Password must be at least 8 characters."));
            Assert.That(response.Problem.Errors["password"], Does.Contain("Password must contain a digit."));
            Assert.That(response.Problem.Errors, Does.ContainKey("fullName"));
        });
    }

    [Test]
    public async Task Register_WithNewEmail_ReturnsCreatedWithToken()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        var credentials = ThrowawayUser.NewCredentials();

        var response = await api.Auth.RegisterAsync(credentials.Email, credentials.Password, credentials.FullName);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(response.Body, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(response.Body!.Token, Is.Not.Empty);
            Assert.That(response.Body.User.Email, Is.EqualTo(credentials.Email));
            Assert.That(response.Body.User.FullName, Is.EqualTo(credentials.FullName));
            Assert.That(response.Body.User.Role, Is.EqualTo("Customer"));
        });
    }

    [Test]
    public async Task Register_WithExistingEmail_ReturnsConflict()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        var existing = await ThrowawayUser.CreateAsync(api);
        var newcomer = ThrowawayUser.NewCredentials();

        var response = await api.Auth.RegisterAsync(existing.Email, newcomer.Password, newcomer.FullName);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(response.Problem?.Detail, Does.Contain(existing.Email));
    }

    [Test]
    public async Task Me_WithValidToken_ReturnsCurrentUser()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        var user = await ThrowawayUser.CreateAsync(api);

        var response = await api.WithToken(user.Token).Auth.MeAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(response.Body, Is.EqualTo(user.User));
    }

    [Test]
    public async Task Me_WithoutToken_ReturnsUnauthorized()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);

        var response = await api.Auth.MeAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(response.Body, Is.Null);
    }

    [Test]
    public async Task Me_WithExpiredToken_ReturnsUnauthorized()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        var expired = await api.TestHelpers.CreateTokenAsync(SeededAccounts.Customer.Email, expiresInSeconds: -60);
        Assert.That(expired.Body, Is.Not.Null, "The test token helper gave no token.");

        var response = await api.WithToken(expired.Body!.Token).Auth.MeAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(response.Body, Is.Null);
    }
}
