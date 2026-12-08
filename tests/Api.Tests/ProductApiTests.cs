using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
namespace Api.Tests;

public class ProductApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static object Body(string sku = "T-100", string name = "Тестовий магніт") =>
        new { sku, name, category = "магніт", unit = "шт", quantity = 5 };

    [Fact]
    //Надсилає POST з новим товаром (T-201)
    public async Task Post_Returns201_AndLocationIsReadable()
    {
        var client = factory.CreateClient();

        var created = await client.PostAsJsonAsync("/api/products", Body("T-201"));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.NotNull(created.Headers.Location);

        var get = await client.GetAsync(created.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
    }


    [Fact]
    //Надсилає POST з порожнім sku і unit, невідомою категорією та quantity: -1. Перевіряє, що відповідь 400
    public async Task Post_InvalidBody_Returns400_WithFieldErrors()
    {
        var client = factory.CreateClient();
        var resp = await client.PostAsJsonAsync("/api/products",
            new { sku = "", name = "X", category = "?", unit = "", quantity = -1 });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        var text = await resp.Content.ReadAsStringAsync();
        Assert.Contains("\"Sku\"", text);
        Assert.Contains("\"Quantity\"", text);
        Assert.DoesNotContain("Exception", text);
    }

    [Fact]
    //Надсилає POST з артикулом SKU-001, який уже є в початкових даних (SampleData). Перевіряє 409 Conflict.
    public async Task Post_DuplicateSku_Returns409()
    {
        var client = factory.CreateClient();
        var resp = await client.PostAsJsonAsync("/api/products", Body("SKU-001"));
        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
    }

    [Fact]
    //Створює товар (T-301), видаляє його за Location і чекає 204. Потім повторний GET за тією ж адресою має дати 404.
    public async Task Delete_Returns204_ThenGetReturns404()
    {
        var client = factory.CreateClient();
        var created = await client.PostAsJsonAsync("/api/products", Body("T-301"));
        var location = created.Headers.Location!;

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(location)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(location)).StatusCode);
    }

    [Fact]
    //Надсилає в тілі { not json. Перевіряє, що відповідь 400, а не 500.
    public async Task Post_BrokenJson_Returns400_Not500()
    {
        var client = factory.CreateClient();
        var resp = await client.PostAsync("/api/products",
            new StringContent("{ not json", System.Text.Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task Cors_AllowsWebOrigin_Only()
    {
        var client = factory.CreateClient();

        var ok = new HttpRequestMessage(HttpMethod.Options, "/api/products");
        ok.Headers.Add("Origin", "http://localhost:5090");
        ok.Headers.Add("Access-Control-Request-Method", "POST");
        var okResp = await client.SendAsync(ok);
        Assert.Equal("http://localhost:5090",
            okResp.Headers.GetValues("Access-Control-Allow-Origin").Single());

        var bad = new HttpRequestMessage(HttpMethod.Options, "/api/products");
        bad.Headers.Add("Origin", "http://evil.example");
        bad.Headers.Add("Access-Control-Request-Method", "POST");
        var badResp = await client.SendAsync(bad);
        Assert.False(badResp.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task List_SortByQuantityDesc_IsOrdered()
    {
        var client = factory.CreateClient();
        var json = await client.GetFromJsonAsync<JsonElement>(
            "/api/products?sortBy=quantity&desc=true&pageSize=100");

        var q = json.GetProperty("items").EnumerateArray()
                    .Select(i => i.GetProperty("quantity").GetInt32()).ToList();
        Assert.Equal(q.OrderByDescending(x => x), q);
    }

    [Fact]
    public async Task List_UnknownSortBy_Returns400()
    {
        var client = factory.CreateClient();
        var resp = await client.GetAsync("/api/products?sortBy=price");
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }
}
