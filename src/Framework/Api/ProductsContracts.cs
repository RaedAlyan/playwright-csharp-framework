namespace Framework.Api;

public sealed record Product(
    int Id,
    string Name,
    string Description,
    decimal Price,
    int Stock,
    bool InStock,
    double Rating,
    int CategoryId,
    string CategoryName,
    DateTime CreatedAtUtc);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount, int TotalPages);
