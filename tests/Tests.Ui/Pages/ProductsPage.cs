using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Tests.Ui.Pages;

/// <summary>
/// The Test Shop's product list: search box, filters, sort and pager. Every filter is kept in the URL,
/// so a filtered list can be opened directly.
/// </summary>
public sealed class ProductsPage
{
    /// <summary>How many products the list shows on each page.</summary>
    public const int PageSize = 12;

    private readonly ILocator root;

    public ProductsPage(IPage page)
    {
        root = page.GetByTestId("products-page");
        Header = new HeaderComponent(page);
    }

    public HeaderComponent Header { get; }

    /// <summary>The search box. The list is searched 400 ms after typing stops.</summary>
    public ILocator SearchInput => root.GetByTestId("search-input");

    /// <summary>The category list. Each option's value is the category id.</summary>
    public ILocator CategoryFilter => root.GetByTestId("category-filter");

    public ILocator MinPriceInput => root.GetByTestId("min-price");

    public ILocator MaxPriceInput => root.GetByTestId("max-price");

    /// <summary>The "In stock only" check box.</summary>
    public ILocator InStockFilter => root.GetByTestId("in-stock-filter");

    /// <summary>The sort list. Its option labels are what users see, such as "Price (low to high)".</summary>
    public ILocator SortSelect => root.GetByTestId("sort-select");

    public ILocator ClearFiltersButton => root.GetByTestId("clear-filters");

    /// <summary>The "N products found" line.</summary>
    public ILocator ResultsCount => root.GetByTestId("results-count");

    /// <summary>The message shown when no product matches the filters.</summary>
    public ILocator NoResults => root.GetByTestId("no-results");

    /// <summary>Every product card on the current page, in the order shown.</summary>
    public ILocator Cards => root.GetByTestId("product-card");

    /// <summary>The names of the product cards on the current page, in the order shown.</summary>
    public ILocator CardNames => Cards.GetByTestId("product-name");

    /// <summary>The category names of the product cards on the current page, in the order shown.</summary>
    public ILocator CardCategories => Cards.GetByTestId("product-category");

    /// <summary>The prices of the product cards on the current page, as shown (such as <c>$34.99</c>), in the order shown.</summary>
    public ILocator CardPrices => Cards.GetByTestId("product-price");

    public PagerComponent Pager => new(root.GetByTestId("pagination"));

    /// <summary>Opens the product list, with <paramref name="query"/> (such as <c>categoryId=2&amp;sort=price_asc</c>) as its filters.</summary>
    public static async Task<ProductsPage> OpenAsync(IPage page, string query = "")
    {
        await page.GotoAsync(query.Length == 0 ? "/products" : $"/products?{query}");
        return new ProductsPage(page);
    }

    /// <summary>The card of the product named exactly <paramref name="productName"/>, if it is on the current page.</summary>
    public ProductCard Card(string productName) =>
        new(Cards.Filter(new()
        {
            Has = root.Page.GetByTestId("product-name").Filter(new() { HasTextRegex = new Regex($"^{Regex.Escape(productName)}$") }),
        }));

    /// <summary>Types into the search box key by key, as a user would.</summary>
    public async Task SearchAsync(string text)
    {
        await SearchInput.ClearAsync();
        await SearchInput.PressSequentiallyAsync(text);
    }

    public Task FilterByCategoryAsync(int categoryId) =>
        CategoryFilter.SelectOptionAsync(new SelectOptionValue { Value = categoryId.ToString(CultureInfo.InvariantCulture) });

    public async Task FilterByPriceAsync(decimal min, decimal max)
    {
        await MinPriceInput.FillAsync(min.ToString(CultureInfo.InvariantCulture));
        await MaxPriceInput.FillAsync(max.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Clicks "In stock only". The check box follows the URL, so it changes state only once the URL has changed:
    /// a click (not <c>CheckAsync</c>, which wants the new state at once) and an auto-waiting assertion after it.
    /// </summary>
    public Task ToggleInStockOnlyAsync() => InStockFilter.ClickAsync();

    public Task SortByAsync(string optionLabel) =>
        SortSelect.SelectOptionAsync(new SelectOptionValue { Label = optionLabel });
}
