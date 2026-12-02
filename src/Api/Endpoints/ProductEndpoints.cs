using System.Security.Cryptography;
using Api.Contracts;
using Api.Filters;
using Core.Abstractions;
using Core.Domain;
using Core.Dto;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints;

public static class ProductEndpoints
{
    public static void MapProducts(this WebApplication app)
    {
        var group = app.MapGroup("/api/products").WithTags("Products");

        // GET: Отримати список товарів з пагінацією, пошуком та сортуванням
        group.MapGet("/", (int? page, int? pageSize, string? search, string? sortBy, bool? desc, ICatalogStore store) =>
        {
            int p = page ?? 1;
            int size = pageSize ?? 10;
            bool isDesc = desc ?? false;
            var allItems = store.List();

            if (!string.IsNullOrWhiteSpace(search))
            {
                allItems = allItems.Where(x =>
                    x.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    x.Sku.Contains(search, StringComparison.OrdinalIgnoreCase)
                ).ToList();
            }

            allItems = (sortBy?.Trim().ToLowerInvariant(), isDesc) switch
            {
                ("name", true) => allItems.OrderByDescending(x => x.Name, StringComparer.CurrentCultureIgnoreCase).ToList(),
                ("name", false) => allItems.OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase).ToList(),
                ("quantity", true) => allItems.OrderByDescending(x => x.Quantity).ToList(),
                ("quantity", false) => allItems.OrderBy(x => x.Quantity).ToList(),
                ("sku", true) => allItems.OrderByDescending(x => x.Sku, StringComparer.OrdinalIgnoreCase).ToList(),
                _ => allItems.OrderBy(x => x.Sku, StringComparer.OrdinalIgnoreCase).ToList()
            };

            var total = allItems.Count;
            var items = allItems
                .Skip((p - 1) * size)
                .Take(size)
                .Select(x => x.ToDto())
                .ToList();

            return TypedResults.Ok(new { items, total });
        });

        // GET: Отримати товар за ID
        group.MapGet("/{id}", Results<Ok<ProductDto>, ProblemHttpResult> (string id, ICatalogStore store) =>
            store.GetById(id) is { } found
                ? TypedResults.Ok(found.ToDto())
                : TypedResults.Problem(statusCode: StatusCodes.Status404NotFound, title: "Item not found", detail: $"Id {id}"));

        // POST: Створити новий товар
        group.MapPost("/", Results<Created<ProductDto>, ValidationProblem> (SaveProductRequest request, ICatalogStore store) =>
        {
            if (!request.TryValidate(out var errors))
                return TypedResults.ValidationProblem(errors);

            var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToLowerInvariant();
            var created = Product.Create(id, request.Sku, request.Name, request.Unit, request.Quantity, "");
            store.Add(created);

            return TypedResults.Created($"/api/products/{created.Id}", created.ToDto());
        })
        .AddEndpointFilter<ValidationFilter<SaveProductRequest>>();

        // PUT: Повністю оновити стан товару за ID
        group.MapPut("/{id}", Results<Ok<ProductDto>, ProblemHttpResult, ValidationProblem> (string id, SaveProductRequest request, ICatalogStore store) =>
        {
            if (store.GetById(id) is null)
                return TypedResults.Problem(statusCode: StatusCodes.Status404NotFound, title: "Item not found", detail: $"Id {id}");

            var replacement = Product.Create(id, request.Sku, request.Name, request.Unit, request.Quantity, "");
            store.Update(replacement);

            return TypedResults.Ok(replacement.ToDto());
        })
        .AddEndpointFilter<ValidationFilter<SaveProductRequest>>();

        // DELETE: Видалити товар за ID
        group.MapDelete("/{id}", Results<NoContent, ProblemHttpResult> (string id, ICatalogStore store) =>
            store.Remove(id)
                ? TypedResults.NoContent()
                : TypedResults.Problem(statusCode: StatusCodes.Status404NotFound, title: "Item not found", detail: $"Id {id}"));
    }
}
