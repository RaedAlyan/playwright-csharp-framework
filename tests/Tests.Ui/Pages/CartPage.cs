using System.Text.RegularExpressions;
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

    public ILocator Subtotal => summary.GetByTestId("summary-subtotal");

    /// <summary>The shipping cost, or <c>Free</c>.</summary>
    public ILocator Shipping => summary.GetByTestId("summary-shipping");

    public ILocator Total => summary.GetByTestId("summary-total");

    public ILocator CheckoutButton => summary.GetByTestId("checkout-button");

    public static async Task<CartPage> OpenAsync(IPage page)
    {
        await page.GotoAsync("/cart");
        return new CartPage(page);
    }

    /// <summary>The row of the product named exactly <paramref name="productName"/>.</summary>
    public CartItemRow Item(string productName) =>
        new(Items.Filter(new()
        {
            Has = root.Page.GetByTestId("cart-item-name").Filter(new() { HasTextRegex = new Regex($"^{Regex.Escape(productName)}$") }),
        }));

    public async Task<CheckoutPage> ProceedToCheckoutAsync()
    {
        await CheckoutButton.ClickAsync();
        return new CheckoutPage(root.Page);
    }
}

/// <summary>One product's row in the cart.</summary>
public sealed class CartItemRow(ILocator root)
{
    public ILocator Root => root;

    /// <summary>The unit price, as shown (such as <c>$14.99</c>).</summary>
    public ILocator Price => root.GetByTestId("cart-item-price");

    /// <summary>The quantity list; its value is the quantity.</summary>
    public ILocator Quantity => root.GetByTestId("cart-item-quantity");

    public ILocator LineTotal => root.GetByTestId("cart-item-total");
}
