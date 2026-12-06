using Microsoft.Playwright;

namespace Tests.Ui.Pages;

/// <summary>The navigation bar at the top of every Test Shop page.</summary>
public sealed class HeaderComponent(IPage page)
{
    private readonly ILocator root = page.GetByTestId("navbar");

    public ILocator HomeLink => root.GetByTestId("nav-home");

    public ILocator ProductsLink => root.GetByTestId("nav-products");

    public ILocator OrdersLink => root.GetByTestId("nav-orders");

    public ILocator CartLink => root.GetByTestId("nav-cart");

    public ILocator CartCount => root.GetByTestId("cart-count");

    public ILocator UserName => root.GetByTestId("nav-user-name");

    public ILocator LogoutButton => root.GetByTestId("logout-button");

    public ILocator LoginLink => root.GetByTestId("nav-login");

    public ILocator RegisterLink => root.GetByTestId("nav-register");

    public Task LogOutAsync() => LogoutButton.ClickAsync();
}
