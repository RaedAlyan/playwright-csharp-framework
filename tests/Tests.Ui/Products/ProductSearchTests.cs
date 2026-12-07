using System.Globalization;
using System.Text.RegularExpressions;
using Allure.NUnit.Attributes;
using Framework.Api;
using Framework.Configuration;
using Framework.TestData;
using Tests.Ui.Pages;
using Tests.Ui.Support;

namespace Tests.Ui.Products;

/// <summary>
/// Read-only checks of the product list against the seeded catalog (ADR-0001). Most run inside one seeded
/// category, whose products no test adds to or removes. The search box waits 400 ms after typing, and the
/// list reloads on every change, so each check relies on Playwright's auto-waiting assertions alone.
/// </summary>
[AllureFeature("Product search")]
public class ProductSearchTests : UiTest
{
    /// <summary>The seeded Books, by name A to Z (names compare by code point, as SQLite does).</summary>
    private static readonly string[] booksByName =
    [
        "Clean Code",
        "Continuous Delivery",
        "Design Patterns",
        "Domain-Driven Design",
        "Refactoring",
        "Test-Driven Development",
        "The Pragmatic Programmer",
        "Working Effectively with Legacy Code",
    ];

    private static readonly string[] booksByPriceHighToLow =
    [
        "Domain-Driven Design",
        "Design Patterns",
        "Working Effectively with Legacy Code",
        "Refactoring",
        "Continuous Delivery",
        "The Pragmatic Programmer",
        "Clean Code",
        "Test-Driven Development",
    ];

    /// <summary>Rating ties (4.4) are broken by name.</summary>
    private static readonly string[] booksByRating =
    [
        "The Pragmatic Programmer",
        "Clean Code",
        "Refactoring",
        "Test-Driven Development",
        "Domain-Driven Design",
        "Working Effectively with Legacy Code",
        "Design Patterns",
        "Continuous Delivery",
    ];

    /// <summary>The seed creates the Books in this order, a day apart, so this is newest first.</summary>
    private static readonly string[] booksByNewest =
    [
        "Working Effectively with Legacy Code",
        "Continuous Delivery",
        "Design Patterns",
        "Test-Driven Development",
        "Domain-Driven Design",
        "Refactoring",
        "The Pragmatic Programmer",
        "Clean Code",
    ];

    /// <summary>
    /// Every sort option but "Name (A–Z)": that is the default, already chosen when the page opens, and
    /// <see cref="FilterByCategory_Books_ShowsOnlyBooks"/> checks the list in that order.
    /// </summary>
    private static IEnumerable<TestCaseData> Sorts()
    {
        yield return new TestCaseData("Name (Z–A)", "name_desc", Enumerable.Reverse(booksByName).ToArray()).SetArgDisplayNames("NameZToA");
        yield return new TestCaseData("Price (low to high)", "price_asc", Enumerable.Reverse(booksByPriceHighToLow).ToArray()).SetArgDisplayNames("PriceLowToHigh");
        yield return new TestCaseData("Price (high to low)", "price_desc", booksByPriceHighToLow).SetArgDisplayNames("PriceHighToLow");
        yield return new TestCaseData("Top rated", "rating_desc", booksByRating).SetArgDisplayNames("TopRated");
        yield return new TestCaseData("Newest", "newest", booksByNewest).SetArgDisplayNames("Newest");
    }

    [Test]
    public async Task Search_WithTypedText_ShowsOnlyMatchingProductsAfterTypingStops()
    {
        var products = await ProductsPage.OpenAsync(Page);
        var notMatching = products.Card(SeededCatalog.CleanCode.Name);
        await Expect(notMatching.Root).ToBeVisibleAsync();

        await products.SearchAsync("pragmatic");

        await Expect(Page).ToHaveURLAsync(new Regex(@"/products\?search=pragmatic$"));
        await Expect(products.Card("The Pragmatic Programmer").Root).ToBeVisibleAsync();
        await Expect(notMatching.Root).ToBeHiddenAsync();
    }

    [Test]
    public async Task Search_WithTextMatchingNothing_ShowsNoResultsMessage()
    {
        var products = await ProductsPage.OpenAsync(Page);

        await products.SearchAsync("no such product zzz");

        await Expect(products.NoResults).ToHaveTextAsync("No products match your filters.");
        await Expect(products.ResultsCount).ToHaveTextAsync("0 products found");
        await Expect(products.Cards).ToHaveCountAsync(0);
    }

    [Test]
    public async Task FilterByCategory_Books_ShowsOnlyBooks()
    {
        var products = await ProductsPage.OpenAsync(Page);
        var books = SeededCatalog.Books;

        await products.FilterByCategoryAsync(books.Id);

        await Expect(Page).ToHaveURLAsync(new Regex($@"/products\?categoryId={books.Id}$"));
        await Expect(products.CardNames).ToHaveTextAsync(booksByName);
        await Expect(products.CardCategories).ToHaveTextAsync(Enumerable.Repeat(books.Name, booksByName.Length));
        await Expect(products.ResultsCount).ToHaveTextAsync($"{booksByName.Length} products found");
    }

    [Test]
    public async Task FilterByPrice_WithMinAndMax_ShowsOnlyPricesInRangeIncludingBounds()
    {
        var books = SeededCatalog.Books;
        var products = await ProductsPage.OpenAsync(Page, $"categoryId={books.Id}");
        await Expect(products.CardNames).ToHaveTextAsync(booksByName);
        const decimal atMin = 32.50m; // Test-Driven Development
        var atMax = SeededCatalog.CleanCode.Price; // $34.99

        await products.FilterByPriceAsync(atMin, atMax);

        await Expect(Page).ToHaveURLAsync(new Regex($@"/products\?categoryId={books.Id}&minPrice=32\.50&maxPrice=34\.99$"));
        // The Books from $32.50 to $34.99, by name: both bounds are included.
        await Expect(products.CardNames).ToHaveTextAsync(["Clean Code", "Test-Driven Development"]);
        await Expect(products.CardPrices).ToHaveTextAsync(["$34.99", "$32.50"]);
    }

    [Test]
    public async Task FilterByInStock_WithinBooks_HidesOnlyTheOutOfStockBook()
    {
        var books = SeededCatalog.Books;
        var products = await ProductsPage.OpenAsync(Page, $"categoryId={books.Id}");
        // Domain-Driven Design is seeded with no stock, and nothing in milestone 1 restocks it.
        var outOfStock = products.Card("Domain-Driven Design");
        await Expect(outOfStock.OutOfStock).ToHaveTextAsync("Out of stock");
        await Expect(outOfStock.AddToCartButton).ToBeHiddenAsync();

        await products.ToggleInStockOnlyAsync();

        await Expect(products.InStockFilter).ToBeCheckedAsync();
        await Expect(Page).ToHaveURLAsync(new Regex($@"/products\?categoryId={books.Id}&inStock=true$"));
        await Expect(products.CardNames).ToHaveTextAsync(booksByName.Where(name => name != "Domain-Driven Design"));
        await Expect(outOfStock.Root).ToBeHiddenAsync();
    }

    [TestCaseSource(nameof(Sorts))]
    public async Task SortBy_WithinBooks_ShowsBooksInThatOrder(string optionLabel, string sortValue, string[] expectedNames)
    {
        var products = await ProductsPage.OpenAsync(Page, $"categoryId={SeededCatalog.Books.Id}");
        await Expect(products.CardNames).ToHaveTextAsync(booksByName);

        await products.SortByAsync(optionLabel);

        await Expect(Page).ToHaveURLAsync(new Regex($"[?&]sort={sortValue}$"));
        await Expect(products.CardNames).ToHaveTextAsync(expectedNames);
    }

    [Test]
    public async Task GoToNextThenPreviousPage_FromFirstPage_ShowsSecondThenFirstPage()
    {
        // The whole catalog is the only list long enough to page through. Nothing in milestone 1 adds or removes
        // products, and the expected pages come from the API rather than from names kept here.
        var firstPage = await ExpectedPageNamesAsync(1);
        var secondPage = await ExpectedPageNamesAsync(2);
        var products = await ProductsPage.OpenAsync(Page);
        await Expect(products.Pager.PageButton(1)).ToHaveAttributeAsync("aria-current", "page");
        await Expect(products.Pager.PreviousButton).ToBeDisabledAsync();

        await products.Pager.NextButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync(new Regex(@"/products\?page=2$"));
        await Expect(products.Pager.PageButton(2)).ToHaveAttributeAsync("aria-current", "page");
        await Expect(products.Pager.PreviousButton).ToBeEnabledAsync();
        await Expect(products.CardNames).ToHaveTextAsync(secondPage);

        await products.Pager.PreviousButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync(new Regex(@"/products\?page=1$"));
        await Expect(products.Pager.PageButton(1)).ToHaveAttributeAsync("aria-current", "page");
        await Expect(products.CardNames).ToHaveTextAsync(firstPage);
    }

    [Test]
    public async Task GoToPage_ByNumber_ShowsThatPage()
    {
        var thirdPage = await ExpectedPageNamesAsync(3);
        var products = await ProductsPage.OpenAsync(Page);

        await products.Pager.PageButton(3).ClickAsync();

        await Expect(Page).ToHaveURLAsync(new Regex(@"/products\?page=3$"));
        await Expect(products.Pager.PageButton(3)).ToHaveAttributeAsync("aria-current", "page");
        await Expect(products.Pager.PageButton(1)).Not.ToHaveAttributeAsync("aria-current", "page");
        await Expect(products.CardNames).ToHaveTextAsync(thirdPage);
    }

    [Test]
    public async Task ChangeFilter_OnSecondPage_GoesBackToFirstPage()
    {
        var products = await ProductsPage.OpenAsync(Page, "page=2");
        await Expect(products.Pager.PageButton(2)).ToHaveAttributeAsync("aria-current", "page");

        await products.FilterByCategoryAsync(SeededCatalog.Books.Id);

        await Expect(Page).ToHaveURLAsync(new Regex($@"/products\?categoryId={SeededCatalog.Books.Id}$"));
        await Expect(products.CardNames).ToHaveTextAsync(booksByName);
    }

    [Test]
    public async Task OpenFilteredUrl_Directly_ShowsFiltersApplied()
    {
        var books = SeededCatalog.Books;

        var products = await ProductsPage.OpenAsync(
            Page, $"search=e&categoryId={books.Id}&minPrice=40&inStock=true&sort=price_asc");

        await Expect(products.SearchInput).ToHaveValueAsync("e");
        await Expect(products.CategoryFilter).ToHaveValueAsync(books.Id.ToString(CultureInfo.InvariantCulture));
        await Expect(products.MinPriceInput).ToHaveValueAsync("40");
        await Expect(products.MaxPriceInput).ToHaveValueAsync("");
        await Expect(products.InStockFilter).ToBeCheckedAsync();
        await Expect(products.SortSelect).ToHaveValueAsync("price_asc");
        // Books from $40 that are in stock, cheapest first; the out-of-stock Domain-Driven Design ($54.00) is left out.
        await Expect(products.CardNames).ToHaveTextAsync(
            ["Continuous Delivery", "Refactoring", "Working Effectively with Legacy Code", "Design Patterns"]);
    }

    [Test]
    public async Task ClearFilters_WithFiltersApplied_EmptiesFiltersAndUrl()
    {
        // A fake clock, so the test can move past the search box's 400 ms wait without a real wait: the filters
        // must still be cleared once it has passed, not only straight after the click.
        await Page.Clock.InstallAsync();
        var products = await ProductsPage.OpenAsync(Page, $"search=code&categoryId={SeededCatalog.Books.Id}&inStock=true");
        await Expect(products.SearchInput).ToHaveValueAsync("code");

        await products.ClearFiltersButton.ClickAsync();
        await ExpectFiltersClearedAsync(products);
        await Page.Clock.RunForAsync(1000);

        await ExpectFiltersClearedAsync(products);
    }

    private async Task ExpectFiltersClearedAsync(ProductsPage products)
    {
        await Expect(Page).ToHaveURLAsync(new Regex("/products$"));
        await Expect(products.SearchInput).ToHaveValueAsync("");
        await Expect(products.CategoryFilter).ToHaveValueAsync("");
        await Expect(products.InStockFilter).Not.ToBeCheckedAsync();
    }

    /// <summary>The names on page <paramref name="page"/> of the unfiltered product list, as the API gives them.</summary>
    private static async Task<IEnumerable<string>> ExpectedPageNamesAsync(int page)
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        var response = await api.Products.ListAsync(new ProductQuery { Page = page, PageSize = ProductsPage.PageSize });
        return response.Body!.Items.Select(p => p.Name).ToList();
    }
}
