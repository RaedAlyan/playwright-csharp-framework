using Framework.Api;
using Microsoft.Playwright;

namespace Tests.Ui.Pages;

/// <summary>The checkout's second step: the payment method, and the card details when paying by card (the default).</summary>
public sealed class PaymentStep(ILocator root)
{
    public ILocator Root => root;

    public ILocator CardMethod => root.GetByTestId("payment-method-card");

    public ILocator PayPalMethod => root.GetByTestId("payment-method-paypal");

    public ILocator CashMethod => root.GetByTestId("payment-method-cash");

    public ILocator CardHolderInput => root.GetByTestId("payment-cardHolder");

    public ILocator CardNumberInput => root.GetByTestId("payment-cardNumber");

    /// <summary>The expiry, as <c>MM/YY</c>.</summary>
    public ILocator CardExpiryInput => root.GetByTestId("payment-cardExpiry");

    public ILocator CardCvvInput => root.GetByTestId("payment-cardCvv");

    public ILocator BackButton => root.GetByTestId("back-to-shipping");

    public ILocator ContinueButton => root.GetByTestId("continue-to-review");

    /// <summary>Chooses to pay by card and fills in the card's details.</summary>
    public async Task FillCardAsync(PaymentInfo card)
    {
        await CardMethod.CheckAsync();
        await CardHolderInput.FillAsync(card.CardHolder ?? "");
        await CardNumberInput.FillAsync(card.CardNumber ?? "");
        await CardExpiryInput.FillAsync(card.CardExpiry ?? "");
        await CardCvvInput.FillAsync(card.CardCvv ?? "");
    }

    public Task ContinueAsync() => ContinueButton.ClickAsync();
}
