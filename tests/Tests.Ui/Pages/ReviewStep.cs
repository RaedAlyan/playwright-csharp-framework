using Microsoft.Playwright;

namespace Tests.Ui.Pages;

/// <summary>The checkout's last step: what will be ordered, where it goes and how it is paid, and the button that places the order.</summary>
public sealed class ReviewStep(ILocator root)
{
    /// <summary>The address, one part per line: name, street, postal code and city with country, phone.</summary>
    public ILocator ShippingAddress => root.GetByTestId("review-shipping");

    /// <summary>The payment, such as <c>Card ending in 4242</c>.</summary>
    public ILocator Payment => root.GetByTestId("review-payment");

    /// <summary>
    /// One line per product, such as <c>2 × Water Bottle — $29.98</c>, in cart order. The lines have no test id of
    /// their own, and tests check their visible text, so they are found by role inside the test-id'd list.
    /// </summary>
    public ILocator ItemLines => root.GetByTestId("review-items").GetByRole(AriaRole.Listitem);

    /// <summary>The button that places the order; its text carries the total, such as <c>Place order ($45.48)</c>.</summary>
    public ILocator PlaceOrderButton => root.GetByTestId("place-order");

    /// <summary>Why the order could not be placed, such as a declined card.</summary>
    public ILocator Error => root.GetByTestId("order-error");

    public Task PlaceOrderAsync() => PlaceOrderButton.ClickAsync();
}
