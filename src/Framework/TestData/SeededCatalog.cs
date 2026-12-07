namespace Framework.TestData;

/// <summary>A category in the Playground's seed data.</summary>
public sealed record SeededCategory(int Id, string Name);

/// <summary>A product in the Playground's seed data, as the Reset creates it.</summary>
public sealed record SeededProduct(int Id, string Name, decimal Price, int Stock, string CategoryName);

/// <summary>
/// Named parts of the seeded catalog (40 products, 8 in each of 5 categories). The Reset recreates the database,
/// so ids are always the same. Tests treat the seeded catalog as read-only (ADR-0001).
/// </summary>
public static class SeededCatalog
{
    public static SeededCategory Electronics { get; } = new(1, "Electronics");

    public static SeededCategory Books { get; } = new(2, "Books");

    public static SeededProduct WirelessHeadphones { get; } = new(1, "Wireless Headphones", 129.99m, 25, "Electronics");

    public static SeededProduct UsbCCharger { get; } = new(4, "USB-C Charger", 24.50m, 100, "Electronics");

    /// <summary>Out of stock. Nothing in milestone 1 restocks it.</summary>
    public static SeededProduct MechanicalKeyboard { get; } = new(5, "Mechanical Keyboard", 89.90m, 0, "Electronics");

    public static SeededProduct CleanCode { get; } = new(9, "Clean Code", 34.99m, 30, "Books");
}
