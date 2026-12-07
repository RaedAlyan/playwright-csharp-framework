using Microsoft.Playwright;

namespace Tests.Ui.Pages;

/// <summary>The Test Shop's cart page: one row per product, and a summary with the totals and the way to checkout.</summary>
public sealed class CartPage
{
    private readonly ILocator root;
    private readonly ILocator summary;

    public CartPage(IPage page)
    {
        root = page.GetByTestId("cart-page");
        summary = root.GetByTestId("cart-summary");
        Header = new HeaderComponent(page);
    }

    public HeaderComponent Header { get; }

    /// <summary>Every product row, in the order shown.</summary>
    public ILocator Items => root.GetByTestId("cart-item");

    /// <summary>The product names of the rows, in the order shown.</summary>
    public ILocator ItemNames => Items.GetByTestId("cart-item-name");

    public ILocator Total => summary.GetByTestId("summary-total");

    public ILocator CheckoutButton => summary.GetByTestId("checkout-button");

    public static async Task<CartPage> OpenAsync(IPage page)
    {
        await page.GotoAsync("/cart");
        return new CartPage(page);
    }

    public async Task<CheckoutPage> ProceedToCheckoutAsync()
    {
        await CheckoutButton.ClickAsync();
        return new CheckoutPage(root.Page);
    }
}
