using Core.Domain;
using CrossApp.Contracts;

namespace Api.Contracts;

public static class ProductMapping
{
    public static ProductDto ToContract(this Product p) =>
        new(p.Id, p.Sku, p.Name, p.Category, p.Unit, p.Quantity, p.Note);
}
