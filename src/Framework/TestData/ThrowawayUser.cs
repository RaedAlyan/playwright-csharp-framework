using System.Net;
using Bogus;
using Framework.Api;

namespace Framework.TestData;

/// <summary>The email, password and name to register a user with.</summary>
public sealed record Credentials(string Email, string Password, string FullName);

/// <summary>
/// A user registered by a single test for its own use, and used by no other test (ADR-0001). A test that
/// changes a user's state (cart, orders, lockout) uses one of these, never a Seeded account.
/// </summary>
public sealed record ThrowawayUser(Credentials Credentials, string Token, User User)
{
    public string Email => Credentials.Email;

    public string Password => Credentials.Password;

    public string FullName => Credentials.FullName;

    /// <summary>Registers a new, unique user through the API.</summary>
    public static async Task<ThrowawayUser> CreateAsync(PlaygroundApiClient api)
    {
        var credentials = NewCredentials();
        var response = await api.Auth.RegisterAsync(credentials.Email, credentials.Password, credentials.FullName);
        if (response.StatusCode != HttpStatusCode.Created || response.Body is null)
        {
            throw new InvalidOperationException(
                $"Could not register a Throwaway user {credentials.Email}: the API returned {(int)response.StatusCode} {response.Problem?.Title}.");
        }

        return new ThrowawayUser(credentials, response.Body.Token, response.Body.User);
    }

    /// <summary>
    /// Puts products in this user's cart through the API, so a test starts with the cart it needs. Throws if the
    /// Playground refuses any of them.
    /// </summary>
    public async Task AddToCartAsync(PlaygroundApiClient api, params (SeededProduct Product, int Quantity)[] items)
    {
        var cart = api.WithToken(Token).Cart;
        foreach (var (product, quantity) in items)
        {
            var response = await cart.AddItemAsync(product.Id, quantity);
            if (response.StatusCode != HttpStatusCode.OK)
            {
                throw new InvalidOperationException(
                    $"Could not add {quantity} of '{product.Name}' to {Email}'s cart: the API returned {(int)response.StatusCode} {response.Problem?.Detail ?? response.Problem?.Title}.");
            }
        }
    }

    /// <summary>
    /// Realistic, unique registration data that the Playground accepts, not yet registered. The email carries
    /// a GUID, so parallel tests never collide, and it is lower case, as the Playground stores it.
    /// </summary>
    public static Credentials NewCredentials()
    {
        var faker = new Faker();
        var firstName = faker.Name.FirstName();
        var lastName = faker.Name.LastName();
        var email = faker.Internet.Email(firstName, lastName, "example.test", Guid.NewGuid().ToString("N")).ToLowerInvariant();

        // Meets the Playground's rules: 8+ characters with upper and lower case, a digit and a special character.
        var password = faker.Internet.Password(10) + "Aa1!";

        return new Credentials(email, password, $"{firstName} {lastName}");
    }
}
