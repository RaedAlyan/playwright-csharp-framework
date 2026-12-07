using System.Text.RegularExpressions;
using Allure.NUnit.Attributes;
using Framework.TestData;
using Tests.Ui.Pages;
using Tests.Ui.Support;

namespace Tests.Ui.Login;

[AllureFeature("Login")]
public class LogoutTests : UiTest
{
    // Logging out only clears this test's browser storage, so a Seeded account is safe to use.
    protected override SeededAccount? StartAs => SeededAccounts.Customer;

    [Test]
    public async Task LogOut_WhenLoggedIn_OpensLoginLoggedOut()
    {
        var home = await HomePage.OpenAsync(Page);

        await home.Header.LogOutAsync();

        await Expect(Page).ToHaveURLAsync(new Regex("/login$"));
        await Expect(home.Header.LoginLink).ToBeVisibleAsync();
        await Expect(home.Header.UserName).ToBeHiddenAsync();
        await Expect(home.Header.CartLink).ToBeHiddenAsync();
    }

    [Test]
    public async Task OpenProtectedPage_AfterLogOut_AsksToLogIn()
    {
        var home = await HomePage.OpenAsync(Page);
        await home.Header.LogOutAsync();

        await Page.GotoAsync("/orders");

        await Expect(new LoginPage(Page).LoginRequiredMessage).ToBeVisibleAsync();
    }
}
