using Framework.Api;
using Microsoft.Playwright;

namespace Tests.Ui.Pages;

/// <summary>The checkout's first step: the shipping address. The full name starts filled with the user's name.</summary>
public sealed class ShippingStep(ILocator root)
{
    public ILocator Root => root;

    public ILocator FullNameInput => root.GetByTestId("shipping-fullName");

    public ILocator PhoneInput => root.GetByTestId("shipping-phone");

    public ILocator AddressInput => root.GetByTestId("shipping-address");

    public ILocator CityInput => root.GetByTestId("shipping-city");

    public ILocator PostalCodeInput => root.GetByTestId("shipping-postalCode");

    /// <summary>The country list; its options are the country names.</summary>
    public ILocator CountrySelect => root.GetByTestId("shipping-country");

    public ILocator ContinueButton => root.GetByTestId("continue-to-payment");

    public async Task FillAsync(ShippingInfo shipping)
    {
        await FullNameInput.FillAsync(shipping.FullName ?? "");
        await PhoneInput.FillAsync(shipping.Phone ?? "");
        await AddressInput.FillAsync(shipping.Address ?? "");
        await CityInput.FillAsync(shipping.City ?? "");
        await PostalCodeInput.FillAsync(shipping.PostalCode ?? "");
        await CountrySelect.SelectOptionAsync(new SelectOptionValue { Label = shipping.Country ?? "" });
    }

    public Task ContinueAsync() => ContinueButton.ClickAsync();
}
