using System.Globalization;

namespace Framework.Api;

/// <summary>The query options of the product list. Options left null are not sent, so the Playground's defaults apply.</summary>
public sealed record ProductQuery
{
    public string? Search { get; init; }

    public int? CategoryId { get; init; }

    public decimal? MinPrice { get; init; }

    public decimal? MaxPrice { get; init; }

    /// <summary>True returns only products in stock. The Playground ignores false.</summary>
    public bool? InStock { get; init; }

    public ProductSort? Sort { get; init; }

    public int? Page { get; init; }

    /// <summary>1 to 100. The Playground's default is 12.</summary>
    public int? PageSize { get; init; }

    internal string ToQueryString()
    {
        var parameters = new List<(string Name, object? Value)>
        {
            ("search", Search),
            ("categoryId", CategoryId),
            ("minPrice", MinPrice),
            ("maxPrice", MaxPrice),
            ("inStock", InStock is null ? null : InStock.Value ? "true" : "false"),
            ("sort", Sort?.ToQueryValue()),
            ("page", Page),
            ("pageSize", PageSize),
        };

        var sent = parameters
            .Where(p => p.Value is not null)
            .Select(p => $"{p.Name}={Uri.EscapeDataString(Convert.ToString(p.Value, CultureInfo.InvariantCulture)!)}")
            .ToList();
        return sent.Count == 0 ? "" : "?" + string.Join('&', sent);
    }
}
