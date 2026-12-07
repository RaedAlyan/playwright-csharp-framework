using Microsoft.Playwright;

namespace Tests.Ui.Pages;

/// <summary>The checkout's order summary: the totals, and the box where a discount code is applied.</summary>
public sealed class OrderSummaryComponent(ILocator root)
{
    public ILocator Subtotal => root.GetByTestId("summary-subtotal");

    /// <summary>The amount taken off, such as <c>−$5.00</c> (with a minus sign, U+2212). Shown only once a code is applied.</summary>
    public ILocator Discount => root.GetByTestId("summary-discount");

    /// <summary>The shipping cost, or <c>Free</c>. Shipping is free from $50 after the discount.</summary>
    public ILocator Shipping => root.GetByTestId("summary-shipping");

    public ILocator Total => root.GetByTestId("summary-total");

    public ILocator DiscountInput => root.GetByTestId("discount-input");

    public ILocator ApplyDiscountButton => root.GetByTestId("apply-discount");

    /// <summary>The message shown once a code is applied, such as <c>10% off any order applied.</c></summary>
    public ILocator DiscountSuccess => root.GetByTestId("discount-success");

    /// <summary>Why a code was refused.</summary>
    public ILocator DiscountError => root.GetByTestId("discount-error");

    public async Task ApplyDiscountAsync(string code)
    {
        await DiscountInput.FillAsync(code);
        await ApplyDiscountButton.ClickAsync();
    }
}
