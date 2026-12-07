using System.Text.RegularExpressions;
using Allure.NUnit.Attributes;
using Framework.Api;
using Framework.Configuration;
using Framework.TestData;
using Tests.Ui.Pages;
using Tests.Ui.Support;

namespace Tests.Ui.Checkout;

/// <summary>
/// Checkout through the UI. Each test has its own Throwaway user, whose cart is filled through the API (ADR-0001).
/// What the Playground stored is checked through the orders API, with NUnit asserts: the page is checked with
/// Playwright's <c>Expect</c>. Orders lower the stock of seeded products, so they only use products with plenty of
/// stock that no test needs a set stock of (ADR-0001).
/// </summary>
[AllureFeature("Checkout")]
public class CheckoutTests : UiTest
{
    private PlaygroundApiClient api = null!;

    [SetUp]
    public void CreateApiClient() => api = new PlaygroundApiClient(PlaygroundSettings.Current);

    [TearDown]
    public void DisposeApiClient() => api.Dispose();

    [Test]
    public async Task CheckOut_ThroughAllThreeSteps_PlacesOrder()
    {
        var user = await ThrowawayUser.CreateAsync(api);
        // $14.99 × 2 + $24.50 = $54.48: free shipping.
        await user.AddToCartAsync(api, (SeededCatalog.WaterBottle, 2), (SeededCatalog.UsbCCharger, 1));
        var shipping = CheckoutDetails.NewShipping(user.FullName);
        var card = CheckoutDetails.WorkingCard(user.FullName);
        await LogInAsAsync(user);

        var cart = await CartPage.OpenAsync(Page);
        await Expect(cart.ItemNames).ToHaveTextAsync([SeededCatalog.WaterBottle.Name, SeededCatalog.UsbCCharger.Name]);
        await Expect(cart.Total).ToHaveTextAsync("$54.48");
        var checkout = await cart.ProceedToCheckoutAsync();

        await Expect(checkout.StepIndicator(CheckoutStep.Shipping)).ToHaveAttributeAsync("aria-current", "step");
        await Expect(checkout.Shipping.FullNameInput).ToHaveValueAsync(user.FullName);
        await checkout.Shipping.FillAsync(shipping);
        await checkout.Shipping.ContinueAsync();

        await Expect(checkout.StepIndicator(CheckoutStep.Payment)).ToHaveAttributeAsync("aria-current", "step");
        await checkout.Payment.FillCardAsync(card);
        await checkout.Payment.ContinueAsync();

        await Expect(checkout.StepIndicator(CheckoutStep.Review)).ToHaveAttributeAsync("aria-current", "step");
        await Expect(checkout.Review.ItemLines).ToHaveTextAsync(["2 × Water Bottle — $29.98", "1 × USB-C Charger — $24.50"]);
        await Expect(checkout.Review.ShippingAddress).ToContainTextAsync(shipping.Address!);
        await Expect(checkout.Review.Payment).ToHaveTextAsync("Card ending in 4242");
        await Expect(checkout.Summary.Shipping).ToHaveTextAsync("Free");
        await Expect(checkout.Review.PlaceOrderButton).ToHaveTextAsync("Place order ($54.48)");

        await checkout.Review.PlaceOrderAsync();

        await Expect(Page).ToHaveURLAsync(OrderDetailsPage.PlacedUrl);
        var details = new OrderDetailsPage(Page);
        var orderId = details.OrderId;
        await Expect(details.PlacedMessage).ToHaveTextAsync($"Thank you! Your order #{orderId} has been placed.");
        await Expect(details.Header.CartCount).ToHaveTextAsync("0");

        var order = await api.WithToken(user.Token).Orders.GetAsync(orderId);
        Assert.That(order.Body, Is.Not.Null, $"Order {orderId} could not be read: {(int)order.StatusCode}.");
        Assert.Multiple(() =>
        {
            Assert.That(order.Body!.Status, Is.EqualTo("Pending"));
            Assert.That(order.Body.UserEmail, Is.EqualTo(user.Email));
            Assert.That(order.Body.Items.Select(i => (i.ProductId, i.Quantity)),
                Is.EquivalentTo(new[] { (SeededCatalog.WaterBottle.Id, 2), (SeededCatalog.UsbCCharger.Id, 1) }));
            Assert.That(order.Body.Subtotal, Is.EqualTo(54.48m));
            Assert.That(order.Body.Discount, Is.Zero);
            Assert.That(order.Body.Shipping, Is.Zero);
            Assert.That(order.Body.Total, Is.EqualTo(54.48m));
            Assert.That(order.Body.ShippingInfo, Is.EqualTo(shipping));
            Assert.That(order.Body.PaymentMethod, Is.EqualTo("card"));
            Assert.That(order.Body.CardLast4, Is.EqualTo("4242"));
        });
    }

    [Test]
    public async Task ApplyDiscount_Save10_TakesTenPercentOffAndUpdatesTotals()
    {
        var checkout = await OpenCheckoutWithCartOfExactly50Async();

        await checkout.Summary.ApplyDiscountAsync("SAVE10");

        await Expect(checkout.Summary.DiscountSuccess).ToHaveTextAsync("10% off any order applied.");
        await Expect(checkout.Summary.Subtotal).ToHaveTextAsync("$50.00");
        await Expect(checkout.Summary.Discount).ToHaveTextAsync("−$5.00");
        await Expect(checkout.Summary.Shipping).ToHaveTextAsync("$5.99");
        await Expect(checkout.Summary.Total).ToHaveTextAsync("$50.99");
        await Expect(checkout.Summary.DiscountError).ToBeHiddenAsync();
    }

    [Test]
    public async Task ApplyDiscount_Expired_ShowsExpiredMessageAndKeepsTotals()
    {
        var checkout = await OpenCheckoutWithCartOfExactly50Async();

        await checkout.Summary.ApplyDiscountAsync("EXPIRED");

        await Expect(checkout.Summary.DiscountError).ToHaveTextAsync("Discount code 'EXPIRED' has expired.");
        await Expect(checkout.Summary.DiscountSuccess).ToBeHiddenAsync();
        await Expect(checkout.Summary.Discount).ToBeHiddenAsync();
        await Expect(checkout.Summary.Shipping).ToHaveTextAsync("Free");
        await Expect(checkout.Summary.Total).ToHaveTextAsync("$50.00");
    }

    [Test]
    public async Task PlaceOrder_WithDeclinedCard_ShowsPaymentErrorAndPlacesNoOrder()
    {
        var user = await ThrowawayUser.CreateAsync(api);
        await user.AddToCartAsync(api, (SeededCatalog.WaterBottle, 1));
        await LogInAsAsync(user);
        var checkout = await CheckoutPage.OpenAsync(Page);
        await checkout.Shipping.FillAsync(CheckoutDetails.NewShipping(user.FullName));
        await checkout.Shipping.ContinueAsync();
        await checkout.Payment.FillCardAsync(CheckoutDetails.DeclinedCard(user.FullName));
        await checkout.Payment.ContinueAsync();
        await Expect(checkout.Review.Payment).ToHaveTextAsync("Card ending in 0002");

        await checkout.Review.PlaceOrderAsync();

        await Expect(checkout.Review.Error).ToHaveTextAsync("Payment declined. Please use a different card.");
        await Expect(Page).ToHaveURLAsync(new Regex("/checkout$"));
        await Expect(checkout.Review.PlaceOrderButton).ToBeEnabledAsync();
        await Expect(checkout.Header.CartCount).ToHaveTextAsync("1");

        // The error is on screen, so the Playground has already answered the order request.
        var orders = await api.WithToken(user.Token).Orders.ListAsync();
        Assert.That(orders.Body, Is.Not.Null, $"The orders could not be read: {(int)orders.StatusCode}.");
        Assert.That(orders.Body, Is.Empty, "A declined card placed an order.");
    }

    /// <summary>
    /// Opens the checkout for a new Throwaway user whose cart is $32.00 + $18.00 = $50.00: just enough for free
    /// shipping, so a discount takes it back under $50.
    /// </summary>
    private async Task<CheckoutPage> OpenCheckoutWithCartOfExactly50Async()
    {
        var user = await ThrowawayUser.CreateAsync(api);
        await user.AddToCartAsync(api, (SeededCatalog.ElectricKettle, 1), (SeededCatalog.ResistanceBands, 1));
        await LogInAsAsync(user);
        var checkout = await CheckoutPage.OpenAsync(Page);
        await Expect(checkout.Summary.Shipping).ToHaveTextAsync("Free");
        await Expect(checkout.Summary.Total).ToHaveTextAsync("$50.00");
        return checkout;
    }
}
