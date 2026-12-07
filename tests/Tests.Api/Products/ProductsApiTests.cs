using System.Net;
using Allure.NUnit;
using Allure.NUnit.Attributes;
using Framework.Api;
using Framework.Configuration;
using Framework.TestData;

namespace Tests.Api.Products;

/// <summary>
/// Read-only checks against the seeded catalog. Other tests may add products or change stock in parallel,
/// so no test asserts on a global total (ADR-0001).
/// </summary>
[AllureNUnit]
[AllureFeature("Products")]
public class ProductsApiTests
{
    [Test]
    public async Task List_WithSearch_ReturnsOnlyMatchingProducts()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);

        var response = await api.Products.ListAsync(new ProductQuery { Search = "headphones", PageSize = 100 });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var items = response.Body!.Items;
        Assert.Multiple(() =>
        {
            Assert.That(items.Select(p => p.Id), Does.Contain(SeededCatalog.WirelessHeadphones.Id));
            Assert.That(
                items,
                Has.All.Matches<Product>(p =>
                    p.Name.Contains("headphones", StringComparison.OrdinalIgnoreCase)
                    || p.Description.Contains("headphones", StringComparison.OrdinalIgnoreCase)));
        });
    }

    [Test]
    public async Task List_WithCategory_ReturnsOnlyThatCategory()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        var books = SeededCatalog.Books;

        var response = await api.Products.ListAsync(new ProductQuery { CategoryId = books.Id, PageSize = 100 });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var items = response.Body!.Items;
        Assert.Multiple(() =>
        {
            Assert.That(items.Select(p => p.Id), Does.Contain(SeededCatalog.CleanCode.Id));
            Assert.That(items.Select(p => p.CategoryId), Has.All.EqualTo(books.Id));
            Assert.That(items.Select(p => p.CategoryName), Has.All.EqualTo(books.Name));
        });
    }

    [Test]
    public async Task List_WithPriceRange_ReturnsOnlyPricesInRangeIncludingBounds()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        var atMinPrice = SeededCatalog.UsbCCharger;
        var atMaxPrice = SeededCatalog.CleanCode;

        var response = await api.Products.ListAsync(
            new ProductQuery { MinPrice = atMinPrice.Price, MaxPrice = atMaxPrice.Price, PageSize = 100 });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var items = response.Body!.Items;
        Assert.Multiple(() =>
        {
            Assert.That(items.Select(p => p.Id), Does.Contain(atMinPrice.Id).And.Contain(atMaxPrice.Id));
            Assert.That(items.Select(p => p.Price), Has.All.InRange(atMinPrice.Price, atMaxPrice.Price));
        });
    }

    [Test]
    public async Task List_WithMinPriceAboveMaxPrice_ReturnsValidationError()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);

        var response = await api.Products.ListAsync(new ProductQuery { MinPrice = 50m, MaxPrice = 10m });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(response.Problem?.Errors, Does.ContainKey("maxPrice"));
    }

    [Test]
    public async Task List_WithoutInStockFilter_IncludesOutOfStockProducts()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        var keyboard = SeededCatalog.MechanicalKeyboard;

        var response = await api.Products.ListAsync(new ProductQuery { Search = keyboard.Name });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(
            response.Body!.Items,
            Has.One.Matches<Product>(p => p.Id == keyboard.Id && p.Stock == 0 && !p.InStock));
    }

    [Test]
    public async Task List_WithInStockFilter_ReturnsOnlyProductsInStock()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);

        var response = await api.Products.ListAsync(new ProductQuery { InStock = true, PageSize = 100 });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var items = response.Body!.Items;
        Assert.Multiple(() =>
        {
            Assert.That(items, Is.Not.Empty);
            Assert.That(items.Select(p => p.Id), Does.Not.Contain(SeededCatalog.MechanicalKeyboard.Id));
            Assert.That(items, Has.All.Matches<Product>(p => p.InStock && p.Stock > 0));
        });
    }

    [TestCase(ProductSort.NameAsc)]
    [TestCase(ProductSort.NameDesc)]
    [TestCase(ProductSort.PriceAsc)]
    [TestCase(ProductSort.PriceDesc)]
    [TestCase(ProductSort.RatingDesc)]
    [TestCase(ProductSort.Newest)]
    public async Task List_WithSort_ReturnsProductsInThatOrder(ProductSort sort)
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);

        var response = await api.Products.ListAsync(new ProductQuery { Sort = sort, PageSize = 100 });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var items = response.Body!.Items;
        // The Playground breaks price and rating ties by name; names compare as SQLite does, by code point.
        var expected = sort switch
        {
            ProductSort.NameAsc => items.OrderBy(p => p.Name, StringComparer.Ordinal),
            ProductSort.NameDesc => items.OrderByDescending(p => p.Name, StringComparer.Ordinal),
            ProductSort.PriceAsc => items.OrderBy(p => p.Price).ThenBy(p => p.Name, StringComparer.Ordinal),
            ProductSort.PriceDesc => items.OrderByDescending(p => p.Price).ThenBy(p => p.Name, StringComparer.Ordinal),
            ProductSort.RatingDesc => items.OrderByDescending(p => p.Rating).ThenBy(p => p.Name, StringComparer.Ordinal),
            ProductSort.Newest => items.OrderByDescending(p => p.CreatedAtUtc),
            _ => throw new ArgumentOutOfRangeException(nameof(sort), sort, null),
        };
        Assert.That(items, Has.Count.GreaterThan(1));
        Assert.That(items.Select(p => p.Id), Is.EqualTo(expected.Select(p => p.Id)));
    }

    [Test]
    public async Task List_WithSecondPage_ReturnsTheNextSliceOfTheList()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        // Two calls must see the same list, so page through a seeded category rather than the whole catalog
        // another test may add products to (ADR-0001).
        var books = SeededCatalog.Books.Id;

        var firstSix = await api.Products.ListAsync(
            new ProductQuery { CategoryId = books, Sort = ProductSort.NameAsc, PageSize = 6 });
        var secondPage = await api.Products.ListAsync(
            new ProductQuery { CategoryId = books, Sort = ProductSort.NameAsc, Page = 2, PageSize = 3 });

        Assert.That(secondPage.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var page = secondPage.Body!;
        Assert.Multiple(() =>
        {
            Assert.That(page.Page, Is.EqualTo(2));
            Assert.That(page.PageSize, Is.EqualTo(3));
            Assert.That(page.TotalPages, Is.EqualTo((int)Math.Ceiling(page.TotalCount / 3.0)));
            Assert.That(page.Items.Select(p => p.Id), Is.EqualTo(firstSix.Body!.Items.Skip(3).Select(p => p.Id)));
        });
    }

    [Test]
    public async Task List_WithPagePastTheEnd_ReturnsNoProducts()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);

        var response = await api.Products.ListAsync(new ProductQuery { Page = 10_000, PageSize = 100 });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(response.Body!.Items, Is.Empty);
    }

    [Test]
    public async Task List_WithPageZero_ReturnsValidationError()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);

        var response = await api.Products.ListAsync(new ProductQuery { Page = 0 });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(response.Problem?.Errors, Does.ContainKey("page"));
    }

    [TestCase(1)]
    [TestCase(100)]
    public async Task List_WithPageSizeAtLimit_ReturnsAtMostThatManyProducts(int pageSize)
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);

        var response = await api.Products.ListAsync(new ProductQuery { PageSize = pageSize });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.Multiple(() =>
        {
            Assert.That(response.Body!.PageSize, Is.EqualTo(pageSize));
            Assert.That(response.Body.Items, Is.Not.Empty.And.Count.LessThanOrEqualTo(pageSize));
        });
    }

    [TestCase(0)]
    [TestCase(101)]
    public async Task List_WithPageSizeOutOfRange_ReturnsValidationError(int pageSize)
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);

        var response = await api.Products.ListAsync(new ProductQuery { PageSize = pageSize });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            response.Problem?.Errors?["pageSize"],
            Does.Contain("Page size must be between 1 and 100."));
    }

    [Test]
    public async Task Get_WithSeededId_ReturnsProduct()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        var headphones = SeededCatalog.WirelessHeadphones;

        var response = await api.Products.GetAsync(headphones.Id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(response.Body, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(response.Body!.Id, Is.EqualTo(headphones.Id));
            Assert.That(response.Body.Name, Is.EqualTo(headphones.Name));
            Assert.That(response.Body.Price, Is.EqualTo(headphones.Price));
            Assert.That(response.Body.CategoryName, Is.EqualTo(headphones.Category.Name));
        });
    }

    [Test]
    public async Task Get_WithUnknownId_ReturnsNotFound()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);

        var response = await api.Products.GetAsync(999_999);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(response.Problem?.Detail, Is.EqualTo("Product 999999 was not found."));
    }
}
