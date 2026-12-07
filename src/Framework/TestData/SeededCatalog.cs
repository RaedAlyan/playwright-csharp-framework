namespace Framework.TestData;

/// <summary>A category in the Playground's seed data.</summary>
public sealed record SeededCategory(int Id, string Name);

/// <summary>A product in the Playground's seed data, as the Reset creates it.</summary>
public sealed record SeededProduct(int Id, string Name, decimal Price, SeededCategory Category);

/// <summary>
/// Named parts of the seeded catalog (40 products, 8 in each of 5 categories). The Reset recreates the database,
/// so ids are always the same. Tests treat the seeded catalog as read-only (ADR-0001).
/// </summary>
public static class SeededCatalog
{
    public static SeededCategory Electronics { get; } = new(1, "Electronics");

    public static SeededCategory Books { get; } = new(2, "Books");

    public static SeededCategory HomeAndKitchen { get; } = new(3, "Home & Kitchen");

    public static SeededCategory Sports { get; } = new(4, "Sports");

    public static SeededCategory Toys { get; } = new(5, "Toys");

    public static SeededProduct WirelessHeadphones { get; } = new(1, "Wireless Headphones", 129.99m, Electronics);

    /// <summary>jane's seeded cart holds 2 of these.</summary>
    public static SeededProduct BluetoothSpeaker { get; } = new(2, "Bluetooth Speaker", 59.99m, Electronics);

    public static SeededProduct UsbCCharger { get; } = new(4, "USB-C Charger", 24.50m, Electronics);

    /// <summary>Out of stock (stock 0). It can't be ordered, and nothing in milestone 1 restocks it.</summary>
    public static SeededProduct MechanicalKeyboard { get; } = new(5, "Mechanical Keyboard", 89.90m, Electronics);

    public static SeededProduct CleanCode { get; } = new(9, "Clean Code", 34.99m, Books);

    /// <summary>With <see cref="ResistanceBands"/>, makes a subtotal of exactly $50.00.</summary>
    public static SeededProduct ElectricKettle { get; } = new(21, "Electric Kettle", 32.00m, HomeAndKitchen);

    /// <summary>Seeded with 150 in stock, so more than 99 can be asked for before stock runs out.</summary>
    public static SeededProduct WaterBottle { get; } = new(28, "Water Bottle", 14.99m, Sports);

    public static SeededProduct ResistanceBands { get; } = new(30, "Resistance Bands", 18.00m, Sports);

    /// <summary>$49.99: one cent under free shipping.</summary>
    public static SeededProduct BuildingBlocks { get; } = new(33, "Building Blocks", 49.99m, Toys);
}
