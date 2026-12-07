namespace Framework.Api;

/// <summary>The product list's sort options. Without one, the Playground sorts by name, A to Z.</summary>
public enum ProductSort
{
    NameAsc,
    NameDesc,
    PriceAsc,
    PriceDesc,
    RatingDesc,
    Newest,
}

internal static class ProductSortExtensions
{
    /// <summary>The value the Playground expects in the <c>sort</c> query parameter.</summary>
    public static string ToQueryValue(this ProductSort sort) => sort switch
    {
        ProductSort.NameAsc => "name_asc",
        ProductSort.NameDesc => "name_desc",
        ProductSort.PriceAsc => "price_asc",
        ProductSort.PriceDesc => "price_desc",
        ProductSort.RatingDesc => "rating_desc",
        ProductSort.Newest => "newest",
        _ => throw new ArgumentOutOfRangeException(nameof(sort), sort, null),
    };
}
