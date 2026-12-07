using System.Globalization;
using Bogus;
using Framework.Api;

namespace Framework.TestData;

/// <summary>Shipping and payment details that the Playground's checkout accepts, or declines on purpose.</summary>
public static class CheckoutDetails
{
    /// <summary>A card number the Playground always declines with 402 Payment Required.</summary>
    public const string DeclinedCardNumber = "4000 0000 0000 0002";

    /// <summary>Any other 16 digits are accepted.</summary>
    public const string WorkingCardNumber = "4242 4242 4242 4242";

    /// <summary>
    /// A realistic shipping address for <paramref name="fullName"/>, in the United States: one of the countries the
    /// checkout page offers. The phone fits the Playground's rule: an optional + and then 7 to 15 digits or spaces
    /// (spaces count toward the 15).
    /// </summary>
    public static ShippingInfo NewShipping(string fullName)
    {
        var faker = new Faker();
        return new ShippingInfo(
            FullName: fullName,
            Address: faker.Address.StreetAddress(),
            City: faker.Address.City(),
            PostalCode: faker.Address.ZipCode("#####"),
            Country: "United States",
            Phone: faker.Phone.PhoneNumber("+1 ### ### ####"));
    }

    /// <summary>A card the Playground accepts, held by <paramref name="cardHolder"/>.</summary>
    public static PaymentInfo WorkingCard(string cardHolder) => Card(cardHolder, WorkingCardNumber);

    /// <summary>A card the Playground declines, held by <paramref name="cardHolder"/>.</summary>
    public static PaymentInfo DeclinedCard(string cardHolder) => Card(cardHolder, DeclinedCardNumber);

    private static PaymentInfo Card(string cardHolder, string number) =>
        new(
            Method: "card",
            CardHolder: cardHolder,
            CardNumber: number,
            CardExpiry: DateTime.UtcNow.AddYears(2).ToString("MM/yy", CultureInfo.InvariantCulture),
            CardCvv: "123");
}
