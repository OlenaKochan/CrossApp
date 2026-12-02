using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Web.Contracts;

namespace Web.Services;

//HTTP-клієнт для звернень із Blazor Web до src/Api
public sealed class ProductsApiClient(HttpClient http)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    // Отримує список товарів із пошуком та сортуванням на боці API (додаткове завдання 2)
    public async Task<List<ProductModel>> ListAsync(
        string? search = null,
        string? sortBy = null,
        bool desc = false,
        CancellationToken ct = default)
    {
        var query = new List<string> { "page=1", "pageSize=100" };

        if (!string.IsNullOrWhiteSpace(search))
            query.Add($"search={Uri.EscapeDataString(search.Trim())}");

        if (!string.IsNullOrWhiteSpace(sortBy))
            query.Add($"sortBy={Uri.EscapeDataString(sortBy)}");

        if (desc)
            query.Add("desc=true");

        var url = "api/products?" + string.Join("&", query);

        using var response = await http.GetAsync(url, ct);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

        if (doc.RootElement.ValueKind == JsonValueKind.Array)
        {
            return doc.RootElement.Deserialize<List<ProductModel>>(JsonOptions) ?? [];
        }

        if (doc.RootElement.ValueKind == JsonValueKind.Object &&
            doc.RootElement.TryGetProperty("items", out var itemsElement))
        {
            return itemsElement.Deserialize<List<ProductModel>>(JsonOptions) ?? [];
        }

        return [];
    }

    // Шукає один товар за ID; при 404 повертає null без падіння винятком
    public async Task<ProductModel?> FindAsync(string id, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"api/products/{id}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ProductModel>(JsonOptions, ct);
    }

    // Створює новий товар (POST api/products)
    public Task<ApiResult> CreateAsync(ProductModel model, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, "api/products", model, ct);

    // Оновлює існуючий товар (PUT api/products/{id})
    public Task<ApiResult> UpdateAsync(ProductModel model, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Put, $"api/products/{model.Id}", model, ct);

    // Видаляє товар за ID (DELETE api/products/{id}) — додаткове завдання 1
    public async Task<ApiResult> DeleteAsync(string id, CancellationToken ct = default)
    {
        try
        {
            using var response = await http.DeleteAsync($"api/products/{id}", ct);
            if (response.IsSuccessStatusCode)
            {
                return new ApiResult(true);
            }
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new ApiResult(false, "Запис не знайдено — можливо, його вже видалили.");
            }
            return new ApiResult(false, $"Сервер повернув помилку {(int)response.StatusCode}.");
        }
        catch (HttpRequestException)
        {
            return new ApiResult(false, "Api недоступний. Перевірте, чи запущено src/Api.");
        }
    }

    // Спільний метод для POST/PUT: обробляє успіх, 404, 409 (конфлікт), 400 (валідація) та недоступний API
    private async Task<ApiResult> SendAsync(
        HttpMethod method,
        string url,
        ProductModel model,
        CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url)
            {
                Content = JsonContent.Create(model)
            };
            using var response = await http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
            {
                return new ApiResult(true);
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new ApiResult(false, "Запис не знайдено — можливо, його вже видалили.");
            }

            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                var conflict = await TryReadProblemAsync(response, ct);
                return new ApiResult(
                    false,
                    conflict?.Detail ?? conflict?.Title ?? "Запис із таким артикулом уже існує.");
            }

            if (response.StatusCode != HttpStatusCode.BadRequest)
            {
                return new ApiResult(false, $"Сервер повернув помилку {(int)response.StatusCode}.");
            }

            var problem = await TryReadProblemAsync(response, ct);
            return new ApiResult(
                false,
                problem?.Title ?? "Дані не пройшли перевірку.",
                problem?.Errors);
        }
        catch (HttpRequestException)
        {
            return new ApiResult(false, "Api недоступний. Перевірте, чи запущено src/Api.");
        }
    }

    // Безпечно читає структуру помилки (ValidationProblem / ProblemDetails) з тіла відповіді
    private static async Task<ValidationProblemResponse?> TryReadProblemAsync(
        HttpResponseMessage response,
        CancellationToken ct)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<ValidationProblemResponse>(JsonOptions, ct);
        }
        catch
        {
            return null;
        }
    }
}