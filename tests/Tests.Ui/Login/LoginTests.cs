using System.Text.RegularExpressions;
using Allure.NUnit.Attributes;
using Framework.Api;
using Framework.Configuration;
using Framework.TestData;
using Tests.Ui.Pages;
using Tests.Ui.Support;

namespace Tests.Ui.Login;

[AllureFeature("Login")]
public class LoginTests : UiTest
{
    [Test]
    public async Task LogIn_WithSeededCustomer_OpensProductsLoggedIn()
    {
        var login = await LoginPage.OpenAsync(Page);
        var customer = SeededAccounts.Customer;

        await login.LogInAsync(customer.Email, customer.Password);

        await Expect(Page).ToHaveURLAsync(new Regex("/products$"));
        await Expect(login.Header.UserName).ToHaveTextAsync("Customer User");
        await Expect(login.Header.LoginLink).ToBeHiddenAsync();
    }

    [Test]
    public async Task LogIn_WithWrongPassword_ShowsInvalidCredentialsMessage()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        // Wrong passwords count toward lockout, so they are only ever sent for a Throwaway user.
        var user = await ThrowawayUser.CreateAsync(api);
        var login = await LoginPage.OpenAsync(Page);

        await login.LogInAsync(user.Email, user.Password + "x");

        await Expect(login.Error).ToHaveTextAsync("Invalid email or password.");
        await Expect(Page).ToHaveURLAsync(new Regex("/login$"));
        await Expect(login.Header.LoginLink).ToBeVisibleAsync();
    }

    [Test]
    public async Task LogIn_WithLockedSeededAccount_ShowsLockedMessage()
    {
        var login = await LoginPage.OpenAsync(Page);
        var locked = SeededAccounts.Locked;

        await login.LogInAsync(locked.Email, locked.Password);

        await Expect(login.Error).ToHaveTextAsync(
            "Your account is locked because of too many failed login attempts. Try again later.");
        await Expect(login.Header.LoginLink).ToBeVisibleAsync();
    }

    [Test]
    public async Task LogIn_WithEmptyFields_ShowsRequiredMessages()
    {
        var login = await LoginPage.OpenAsync(Page);

        await login.SubmitButton.ClickAsync();

        await Expect(login.EmailError).ToHaveTextAsync("Email is required.");
        await Expect(login.PasswordError).ToHaveTextAsync("Password is required.");
        await Expect(login.EmailInput).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(login.PasswordInput).ToHaveAttributeAsync("aria-invalid", "true");
    }

    [Test]
    public async Task LogIn_WithEmailOnly_ShowsOnlyPasswordRequired()
    {
        var login = await LoginPage.OpenAsync(Page);

        await login.LogInAsync(ThrowawayUser.NewCredentials().Email, "");

        await Expect(login.PasswordError).ToHaveTextAsync("Password is required.");
        await Expect(login.EmailError).ToBeHiddenAsync();
        await Expect(login.Header.LoginLink).ToBeVisibleAsync();
    }

    [Test]
    public async Task TogglePassword_ShowThenHide_RevealsThenMasksPassword()
    {
        var login = await LoginPage.OpenAsync(Page);
        await login.PasswordInput.FillAsync("Secret123!");
        await Expect(login.PasswordInput).ToHaveAttributeAsync("type", "password");
        await Expect(login.PasswordToggle).ToHaveAccessibleNameAsync("Show password");

        await login.PasswordToggle.ClickAsync();

        await Expect(login.PasswordInput).ToHaveAttributeAsync("type", "text");
        await Expect(login.PasswordInput).ToHaveValueAsync("Secret123!");
        await Expect(login.PasswordToggle).ToHaveAccessibleNameAsync("Hide password");

        await login.PasswordToggle.ClickAsync();

        await Expect(login.PasswordInput).ToHaveAttributeAsync("type", "password");
        await Expect(login.PasswordToggle).ToHaveAccessibleNameAsync("Show password");
    }

    [Test]
    public async Task LogIn_AfterOpeningProtectedPage_ReturnsToRequestedPage()
    {
        await Page.GotoAsync("/orders");
        var login = new LoginPage(Page);
        await Expect(Page).ToHaveURLAsync(new Regex(@"/login\?returnUrl=%2Forders$"));
        await Expect(login.LoginRequiredMessage).ToHaveTextAsync("Please log in to continue.");
        var customer = SeededAccounts.Customer;

        await login.LogInAsync(customer.Email, customer.Password);

        await Expect(Page).ToHaveURLAsync(new Regex("/orders$"));
        await Expect(login.Header.UserName).ToHaveTextAsync("Customer User");
    }
}
