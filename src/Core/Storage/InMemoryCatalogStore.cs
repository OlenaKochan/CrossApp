using Core.Abstractions;
using Core.Domain;

namespace Core.Storage;

public sealed class InMemoryCatalogStore(IEnumerable<Product>? seed = null) : ICatalogStore
{
    private readonly Dictionary<string, Product> _items = (seed ?? []).ToDictionary(p => p.Id, StringComparer.OrdinalIgnoreCase);
    public IReadOnlyList<Product> List() => _items.Values.ToList();
    public Product? GetById(string id) => _items.GetValueOrDefault(id);
    public void Add(Product item)
    {
        ArgumentNullException.ThrowIfNull(item);
        // Перевірка на унікальність SKU (викидає DomainException -> мапиться на 409 Conflict)
        if (_items.Values.Any(p => p.Sku.Equals(item.Sku, StringComparison.OrdinalIgnoreCase)))
        {
            throw new DomainException($"Товар з артикулом '{item.Sku}' уже існує.");
        }
        if (_items.ContainsKey(item.Id))
            throw new InvalidOperationException($"Запис з id={item.Id} уже існує.");
        _items.Add(item.Id, item);
    }

    public void Update(Product item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (!_items.ContainsKey(item.Id))
            throw new InvalidOperationException($"Неможливо оновити: запис з id={item.Id} відсутній.");

        _items[item.Id] = item;
    }

    public bool Remove(string id) => _items.Remove(id);

    public IReadOnlyList<Product> Find(Func<Product, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        return _items.Values.Where(predicate).ToList();
    }
}
