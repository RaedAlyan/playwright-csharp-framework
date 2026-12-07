using System.Net;
using Allure.NUnit;
using Allure.NUnit.Attributes;
using Framework.Api;
using Framework.Configuration;
using Framework.TestData;

namespace Tests.Api.Cart;

/// <summary>Every test that changes a cart uses its own Throwaway user; Seeded accounts' carts are only read (ADR-0001).</summary>
[AllureNUnit]
[AllureFeature("Cart")]
public class CartApiTests
{
    [Test]
    public async Task Get_ForNewThrowawayUser_ReturnsEmptyCart()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        var user = await ThrowawayUser.CreateAsync(api);

        var response = await api.WithToken(user.Token).Cart.GetAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(response.Body, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(response.Body!.Items, Is.Empty);
            Assert.That(response.Body.TotalQuantity, Is.Zero);
            Assert.That(response.Body.Subtotal, Is.Zero);
            Assert.That(response.Body.Shipping, Is.Zero, "No shipping on an empty cart");
            Assert.That(response.Body.Total, Is.Zero);
        });
    }

    [Test]
    public async Task AddItem_WithSeededProduct_ReturnsCartWithLineAndTotals()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        var user = await ThrowawayUser.CreateAsync(api);
        var cleanCode = SeededCatalog.CleanCode;

        var response = await api.WithToken(user.Token).Cart.AddItemAsync(cleanCode.Id, quantity: 1);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(response.Body?.Items, Has.Count.EqualTo(1));
        var line = response.Body!.Items[0];
        Assert.Multiple(() =>
        {
            Assert.That(line.ProductId, Is.EqualTo(cleanCode.Id));
            Assert.That(line.ProductName, Is.EqualTo(cleanCode.Name));
            Assert.That(line.UnitPrice, Is.EqualTo(34.99m));
            Assert.That(line.Quantity, Is.EqualTo(1));
            Assert.That(line.LineTotal, Is.EqualTo(34.99m));
            Assert.That(response.Body.TotalQuantity, Is.EqualTo(1));
            Assert.That(response.Body.Subtotal, Is.EqualTo(34.99m));
            Assert.That(response.Body.Shipping, Is.EqualTo(5.99m), "Shipping under $50");
            Assert.That(response.Body.Total, Is.EqualTo(40.98m));
        });
    }

    [Test]
    public async Task Get_WithSubtotalJustUnder50_ChargesShipping()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        var user = await ThrowawayUser.CreateAsync(api);
        await user.AddToCartAsync(api, (SeededCatalog.BuildingBlocks, 1));

        var response = await api.WithToken(user.Token).Cart.GetAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.Multiple(() =>
        {
            Assert.That(response.Body!.Subtotal, Is.EqualTo(49.99m));
            Assert.That(response.Body.Shipping, Is.EqualTo(5.99m));
            Assert.That(response.Body.Total, Is.EqualTo(55.98m));
        });
    }

    [Test]
    public async Task Get_WithSubtotalOfExactly50_HasFreeShipping()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        var user = await ThrowawayUser.CreateAsync(api);
        await user.AddToCartAsync(api, (SeededCatalog.ElectricKettle, 1), (SeededCatalog.ResistanceBands, 1));

        var response = await api.WithToken(user.Token).Cart.GetAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.Multiple(() =>
        {
            Assert.That(response.Body!.Items, Has.Count.EqualTo(2));
            Assert.That(response.Body.TotalQuantity, Is.EqualTo(2));
            Assert.That(response.Body.Subtotal, Is.EqualTo(50.00m));
            Assert.That(response.Body.Shipping, Is.Zero, "Free shipping from $50");
            Assert.That(response.Body.Total, Is.EqualTo(50.00m));
        });
    }

    [Test]
    public async Task ChangeQuantity_OfItemInCart_UpdatesLineAndTotals()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        var user = await ThrowawayUser.CreateAsync(api);
        var cleanCode = SeededCatalog.CleanCode;
        await user.AddToCartAsync(api, (cleanCode, 1));

        var response = await api.WithToken(user.Token).Cart.ChangeQuantityAsync(cleanCode.Id, quantity: 3);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(response.Body?.Items, Has.Count.EqualTo(1));
        Assert.Multiple(() =>
        {
            Assert.That(response.Body!.Items[0].Quantity, Is.EqualTo(3));
            Assert.That(response.Body.Items[0].LineTotal, Is.EqualTo(104.97m));
            Assert.That(response.Body.TotalQuantity, Is.EqualTo(3));
            Assert.That(response.Body.Subtotal, Is.EqualTo(104.97m));
            Assert.That(response.Body.Shipping, Is.Zero, "Free shipping from $50");
            Assert.That(response.Body.Total, Is.EqualTo(104.97m));
        });
    }

    [Test]
    public async Task RemoveItem_InCart_ReturnsNoContentAndKeepsOtherItems()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        var user = await ThrowawayUser.CreateAsync(api);
        await user.AddToCartAsync(api, (SeededCatalog.CleanCode, 1), (SeededCatalog.ResistanceBands, 2));
        var cart = api.WithToken(user.Token).Cart;

        var response = await cart.RemoveItemAsync(SeededCatalog.CleanCode.Id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        var after = await cart.GetAsync();
        Assert.That(after.Body?.Items, Has.Count.EqualTo(1));
        Assert.Multiple(() =>
        {
            Assert.That(after.Body!.Items[0].ProductId, Is.EqualTo(SeededCatalog.ResistanceBands.Id));
            Assert.That(after.Body.Items[0].Quantity, Is.EqualTo(2));
            Assert.That(after.Body.Subtotal, Is.EqualTo(36.00m));
            Assert.That(after.Body.Shipping, Is.EqualTo(5.99m));
            Assert.That(after.Body.Total, Is.EqualTo(41.99m));
        });
    }

    [Test]
    public async Task Empty_CartWithItems_ReturnsNoContentAndLeavesCartEmpty()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        var user = await ThrowawayUser.CreateAsync(api);
        await user.AddToCartAsync(api, (SeededCatalog.CleanCode, 2), (SeededCatalog.ElectricKettle, 1));
        var cart = api.WithToken(user.Token).Cart;

        var response = await cart.EmptyAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        var after = await cart.GetAsync();
        Assert.Multiple(() =>
        {
            Assert.That(after.Body!.Items, Is.Empty);
            Assert.That(after.Body.TotalQuantity, Is.Zero);
            Assert.That(after.Body.Total, Is.Zero);
        });
    }

    [Test]
    public async Task AddItem_MoreThan99OfOneProduct_ReturnsConflict()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        var user = await ThrowawayUser.CreateAsync(api);
        var waterBottle = SeededCatalog.WaterBottle;
        // The Playground checks stock before the 99 limit, so this needs at least 100 in stock.
        Assert.That(await CurrentStockAsync(api, waterBottle), Is.GreaterThanOrEqualTo(100), $"Too few '{waterBottle.Name}' left to reach the 99 limit.");
        await user.AddToCartAsync(api, (waterBottle, 99));

        var response = await api.WithToken(user.Token).Cart.AddItemAsync(waterBottle.Id, quantity: 1);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(response.Problem?.Detail, Is.EqualTo("You can buy at most 99 of one product."));
    }

    [Test]
    public async Task AddItem_100InOneGo_ReturnsValidationError()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        var user = await ThrowawayUser.CreateAsync(api);

        var response = await api.WithToken(user.Token).Cart.AddItemAsync(SeededCatalog.WaterBottle.Id, quantity: 100);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(response.Problem?.Errors?["quantity"], Is.EqualTo(new[] { "Quantity must be between 1 and 99." }));
    }

    [Test]
    public async Task AddItem_MoreThanStock_ReturnsConflict()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        var user = await ThrowawayUser.CreateAsync(api);
        var cleanCode = SeededCatalog.CleanCode;
        var stock = await CurrentStockAsync(api, cleanCode);

        var response = await api.WithToken(user.Token).Cart.AddItemAsync(cleanCode.Id, quantity: stock + 1);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(response.Problem?.Detail, Does.Match($@"^Only \d+ of '{cleanCode.Name}' in stock\.$"));
    }

    [Test]
    public async Task AddItem_OutOfStockProduct_ReturnsConflict()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        var user = await ThrowawayUser.CreateAsync(api);
        var keyboard = SeededCatalog.MechanicalKeyboard;

        var response = await api.WithToken(user.Token).Cart.AddItemAsync(keyboard.Id, quantity: 1);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(response.Problem?.Detail, Is.EqualTo($"'{keyboard.Name}' is out of stock."));
    }

    [Test]
    public async Task ChangeQuantity_MoreThanStock_ReturnsConflictAndKeepsQuantity()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        var user = await ThrowawayUser.CreateAsync(api);
        var cleanCode = SeededCatalog.CleanCode;
        await user.AddToCartAsync(api, (cleanCode, 1));
        var stock = await CurrentStockAsync(api, cleanCode);
        var cart = api.WithToken(user.Token).Cart;

        var response = await cart.ChangeQuantityAsync(cleanCode.Id, quantity: stock + 1);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(response.Problem?.Detail, Does.Match($@"^Only \d+ of '{cleanCode.Name}' in stock\.$"));
        var after = await cart.GetAsync();
        Assert.That(after.Body?.Items.Single().Quantity, Is.EqualTo(1));
    }

    [Test]
    public async Task AddItem_UnknownProduct_ReturnsNotFound()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        var user = await ThrowawayUser.CreateAsync(api);

        var response = await api.WithToken(user.Token).Cart.AddItemAsync(productId: 999_999, quantity: 1);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(response.Problem?.Detail, Is.EqualTo("Product 999999 was not found."));
    }

    [Test]
    public async Task RemoveItem_NotInCart_ReturnsNotFound()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        var user = await ThrowawayUser.CreateAsync(api);

        var response = await api.WithToken(user.Token).Cart.RemoveItemAsync(SeededCatalog.CleanCode.Id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task AddItem_WithoutToken_ReturnsUnauthorized()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);

        var response = await api.Cart.AddItemAsync(SeededCatalog.CleanCode.Id, quantity: 1);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(response.Body, Is.Null);
    }

    [Test]
    public async Task Get_WithoutToken_ReturnsUnauthorized()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);

        var response = await api.Cart.GetAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(response.Body, Is.Null);
    }

    [Test]
    public async Task Get_AsSeededJane_ReturnsHerTwoSeededBluetoothSpeakers()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        var jane = SeededAccounts.Jane;
        var login = await api.Auth.LoginAsync(jane.Email, jane.Password);
        Assert.That(login.Body, Is.Not.Null, "jane could not log in.");

        // Read only: no test changes a Seeded account's cart, so jane's stays as the Reset left it.
        var response = await api.WithToken(login.Body!.Token).Cart.GetAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(response.Body?.Items, Has.Count.EqualTo(1));
        Assert.Multiple(() =>
        {
            Assert.That(response.Body!.Items[0].ProductId, Is.EqualTo(SeededCatalog.BluetoothSpeaker.Id));
            Assert.That(response.Body.Items[0].Quantity, Is.EqualTo(2));
            Assert.That(response.Body.TotalQuantity, Is.EqualTo(2));
            Assert.That(response.Body.Total, Is.EqualTo(119.98m));
        });
    }

    /// <summary>The product's stock now, which can be lower than seeded once orders are placed.</summary>
    private static async Task<int> CurrentStockAsync(PlaygroundApiClient api, SeededProduct product)
    {
        var response = await api.Products.GetAsync(product.Id);
        Assert.That(response.Body, Is.Not.Null, $"Could not read the stock of '{product.Name}'.");
        return response.Body!.Stock;
    }
}
