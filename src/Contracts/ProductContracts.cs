namespace CrossApp.Contracts;

public sealed record ProductDto(
    string Id, string Sku, string Name, string Category,
    string Unit, int Quantity, string? Note);

public sealed record SaveProductRequest(
    string Sku, string Name, string Category, string Unit, int Quantity, string? Note = null);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total);
