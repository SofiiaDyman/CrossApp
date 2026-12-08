using System.Net;
using System.Net.Http.Json;
using CrossApp.Contracts;
using Web.Contracts;

namespace Web.Services;

public sealed class ProductsApiClient(HttpClient http)
{
    public async Task<PagedResult<ProductModel>> ListAsync(
        string? search = null, string sortBy = "sku", bool desc = false,
        CancellationToken ct = default)
    {
        var url = $"api/products?pageSize=100&sortBy={sortBy}&desc={desc.ToString().ToLowerInvariant()}";
        if (!string.IsNullOrWhiteSpace(search))
            url += $"&search={Uri.EscapeDataString(search.Trim())}";

        var page = await http.GetFromJsonAsync<PagedResult<ProductDto>>(url, ct);
        return page is null
            ? new PagedResult<ProductModel>([], 0)
            : new PagedResult<ProductModel>(page.Items.Select(ToModel).ToList(), page.Total);
    }

    public async Task<ProductModel?> FindAsync(string id, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"api/products/{Uri.EscapeDataString(id)}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        var dto = await response.Content.ReadFromJsonAsync<ProductDto>(ct);
        return dto is null ? null : ToModel(dto);
    }

    public Task<ApiResult> CreateAsync(ProductModel m, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, "api/products", m, ct);

    public Task<ApiResult> UpdateAsync(ProductModel m, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Put, $"api/products/{Uri.EscapeDataString(m.Id)}", m, ct);

    public Task<ApiResult> DeleteAsync(string id, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Delete, $"api/products/{Uri.EscapeDataString(id)}", null, ct);

    private async Task<ApiResult> SendAsync(HttpMethod method, string url,
                                            ProductModel? model, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url);
            if (model is not null)
                request.Content = JsonContent.Create(ToRequest(model));

            using var response = await http.SendAsync(request, ct);
            if (response.IsSuccessStatusCode) return new ApiResult(true);

            switch (response.StatusCode)
            {
                case HttpStatusCode.NotFound:
                    return new ApiResult(false, "Запис не знайдено - можливо, його вже видалили.");
                case HttpStatusCode.Conflict:
                    var conflict = await ReadProblemAsync(response, ct);
                    return new ApiResult(false, conflict?.Detail ?? "Порушено бізнес-правило.");
                case HttpStatusCode.BadRequest:
                    var problem = await ReadProblemAsync(response, ct);
                    return new ApiResult(false,
                        problem?.Errors is { Count: > 0 }
                            ? "Дані не пройшли перевірку."
                            : problem?.Detail ?? "Дані не пройшли перевірку.",
                        problem?.Errors);
                default:
                    return new ApiResult(false, $"Сервер повернув {(int)response.StatusCode}.");
            }
        }
        catch (HttpRequestException)
        {
            return new ApiResult(false, "Api недоступний. Перевірте, чи запущено src/Api.");
        }
    }

    private static async Task<ValidationProblemResponse?> ReadProblemAsync(
        HttpResponseMessage response, CancellationToken ct)
    {
        try { return await response.Content.ReadFromJsonAsync<ValidationProblemResponse>(ct); }
        catch (System.Text.Json.JsonException) { return null; }
    }

    private static ProductModel ToModel(ProductDto d) => new()
    {
        Id = d.Id,
        Sku = d.Sku,
        Name = d.Name,
        Category = d.Category,
        Unit = d.Unit,
        Quantity = d.Quantity,
        Note = d.Note
    };

    private static SaveProductRequest ToRequest(ProductModel m) =>
        new(m.Sku, m.Name, m.Category, m.Unit, m.Quantity, m.Note);
}
