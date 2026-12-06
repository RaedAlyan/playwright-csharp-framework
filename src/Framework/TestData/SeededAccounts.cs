namespace Framework.TestData;

/// <summary>A fixed user the Reset creates. Tests may read Seeded accounts but never change them (ADR-0001).</summary>
public sealed record SeededAccount(string Email, string Password, string Role);

/// <summary>The four Seeded accounts in the Playground's seed data.</summary>
public static class SeededAccounts
{
    public static SeededAccount Admin { get; } = new("admin@test.com", "Admin123!", "Admin");

    /// <summary>Has 2 orders: 1 Delivered, 1 Pending.</summary>
    public static SeededAccount Customer { get; } = new("customer@test.com", "Customer123!", "Customer");

    /// <summary>Starts with 2 items in the cart.</summary>
    public static SeededAccount Jane { get; } = new("jane@test.com", "Jane123!", "Customer");

    /// <summary>Always locked: login returns 423.</summary>
    public static SeededAccount Locked { get; } = new("locked@test.com", "Locked123!", "Customer");
}
