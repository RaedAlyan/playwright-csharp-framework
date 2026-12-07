using Microsoft.Playwright;

namespace Tests.Ui.Pages;

/// <summary>One product's card in the product list.</summary>
public sealed class ProductCard(ILocator root)
{
    public ILocator Root => root;

    public ILocator AddToCartButton => root.GetByTestId("add-to-cart");

    /// <summary>Shown instead of the add button when the product is out of stock.</summary>
    public ILocator OutOfStock => root.GetByTestId("out-of-stock");
}
