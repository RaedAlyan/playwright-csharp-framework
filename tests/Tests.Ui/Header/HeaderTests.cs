using Allure.NUnit.Attributes;
using Framework.TestData;
using Tests.Ui.Pages;
using Tests.Ui.Support;

namespace Tests.Ui.Header;

[AllureFeature("Header")]
public class HeaderTests : UiTest
{
    protected override SeededAccount? StartAs => SeededAccounts.Customer;

    [Test]
    public async Task OpenHome_AsSeededCustomer_ShowsLoggedInHeader()
    {
        var home = await HomePage.OpenAsync(Page);

        await Expect(home.Header.UserName).ToHaveTextAsync("Customer User");
        await Expect(home.Header.LogoutButton).ToBeVisibleAsync();
        await Expect(home.Header.CartLink).ToBeVisibleAsync();
        await Expect(home.Header.LoginLink).ToBeHiddenAsync();
    }
}
