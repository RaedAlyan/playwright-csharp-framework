using Microsoft.Playwright;

namespace Tests.Ui.Pages;

/// <summary>
/// The Test Shop's checkout: three steps (Shipping → Payment → Review), one shown at a time, beside an order summary
/// with the discount code box. Leaving the page loses what was entered.
/// </summary>
public sealed class CheckoutPage
{
    private readonly ILocator root;

    public CheckoutPage(IPage page)
    {
        root = page.GetByTestId("checkout-page");
        Header = new HeaderComponent(page);
        Shipping = new ShippingStep(root.GetByTestId("shipping-form"));
        Payment = new PaymentStep(root.GetByTestId("payment-form"));
        Review = new ReviewStep(root.GetByTestId("review-step"));
        Summary = new OrderSummaryComponent(root.GetByTestId("order-summary"));
    }

    public HeaderComponent Header { get; }

    public ShippingStep Shipping { get; }

    public PaymentStep Payment { get; }

    public ReviewStep Review { get; }

    public OrderSummaryComponent Summary { get; }

    /// <summary>The step's name in the step list; the current one has <c>aria-current="step"</c>.</summary>
    public ILocator StepIndicator(CheckoutStep step) => root.GetByTestId($"step-{step.ToString().ToLowerInvariant()}");

    public static async Task<CheckoutPage> OpenAsync(IPage page)
    {
        await page.GotoAsync("/checkout");
        return new CheckoutPage(page);
    }
}

/// <summary>The checkout's steps, in order.</summary>
public enum CheckoutStep
{
    Shipping,
    Payment,
    Review,
}
