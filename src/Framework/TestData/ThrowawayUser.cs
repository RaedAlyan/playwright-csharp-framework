using System.Net;
using Bogus;
using Framework.Api;

namespace Framework.TestData;

/// <summary>The email, password and name to register a user with.</summary>
public sealed record Credentials(string Email, string Password, string FullName);

/// <summary>
/// A user registered by a single test for its own use, and used by no other test (ADR-0001). A test that
/// changes a user's state (cart, orders, lockout) uses one of these, never a Seeded account. It comes logged in:
/// <see cref="Cart"/> and <see cref="Orders"/> call the API as this user, through the client it was created with,
/// so they stop working once that client is disposed.
/// </summary>
public sealed class ThrowawayUser
{
    private ThrowawayUser(Credentials credentials, AuthResponse registration, PlaygroundApiClient api)
    {
        Credentials = credentials;
        Token = registration.Token;
        User = registration.User;
        var loggedIn = api.WithToken(Token);
        Cart = loggedIn.Cart;
        Orders = loggedIn.Orders;
    }

    public Credentials Credentials { get; }

    /// <summary>The user's login token, for a test of the token itself or a browser login.</summary>
    public string Token { get; }

    public User User { get; }

    public string Email => Credentials.Email;

    public string Password => Credentials.Password;

    public string FullName => Credentials.FullName;

    /// <summary>This user's cart.</summary>
    public CartApi Cart { get; }

    /// <summary>This user's orders.</summary>
    public OrdersApi Orders { get; }

    /// <summary>Registers a new, unique user through <paramref name="api"/>, which the user then calls the API with.</summary>
    public static async Task<ThrowawayUser> CreateAsync(PlaygroundApiClient api)
    {
        var credentials = NewCredentials();
        var response = await api.Auth.RegisterAsync(credentials.Email, credentials.Password, credentials.FullName);
        if (response.StatusCode != HttpStatusCode.Created || response.Body is null)
        {
            throw new InvalidOperationException(
                $"Could not register a Throwaway user {credentials.Email}: the API returned {(int)response.StatusCode} {response.Problem?.Title}.");
        }

        return new ThrowawayUser(credentials, response.Body, api);
    }

    /// <summary>
    /// Puts products in this user's cart, so a test starts with the cart it needs. Throws if the Playground refuses
    /// any of them.
    /// </summary>
    public async Task AddToCartAsync(params (SeededProduct Product, int Quantity)[] items)
    {
        foreach (var (product, quantity) in items)
        {
            var response = await Cart.AddItemAsync(product.Id, quantity);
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
