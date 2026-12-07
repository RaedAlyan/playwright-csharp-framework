using Microsoft.Playwright;

namespace Tests.Ui.Pages;

/// <summary>The Test Shop's login page, also where signed-out visitors land when they open a page that needs a login.</summary>
public sealed class LoginPage
{
    private readonly ILocator root;

    public LoginPage(IPage page)
    {
        root = page.GetByTestId("login-page");
        Header = new HeaderComponent(page);
    }

    public HeaderComponent Header { get; }

    public ILocator EmailInput => root.GetByTestId("login-email");

    public ILocator PasswordInput => root.GetByTestId("login-password");

    /// <summary>The button that shows or hides the password as typed.</summary>
    public ILocator PasswordToggle => root.GetByTestId("toggle-password");

    public ILocator EmailError => root.GetByTestId("login-email-error");

    public ILocator PasswordError => root.GetByTestId("login-password-error");

    public ILocator SubmitButton => root.GetByTestId("login-submit");

    /// <summary>The notice shown when a signed-out visitor was sent here from a page that needs a login.</summary>
    public ILocator LoginRequiredMessage => root.GetByTestId("login-required");

    /// <summary>The message shown when the Playground refuses the login, such as a wrong password or a locked account.</summary>
    public ILocator LoginError => root.GetByTestId("login-error");

    public static async Task<LoginPage> OpenAsync(IPage page)
    {
        await page.GotoAsync("/login");
        return new LoginPage(page);
    }

    public async Task LogInAsync(string email, string password)
    {
        await EmailInput.FillAsync(email);
        await PasswordInput.FillAsync(password);
        await SubmitButton.ClickAsync();
    }
}
