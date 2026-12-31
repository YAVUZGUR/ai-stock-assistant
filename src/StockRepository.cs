using System.Text.Json;

namespace AiStockAssistant;

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public int Stock { get; set; }
    public decimal Price { get; set; }
}

/// <summary>Reads and writes products in a JSON file.</summary>
public class StockRepository
{
    private readonly string _path;
    private readonly List<Product> _products;

    public StockRepository(string path)
    {
        _path = path;
        _products = JsonSerializer.Deserialize<List<Product>>(File.ReadAllText(path)) ?? new();
    }

    public List<Product> Search(string text) => _products
        .Where(p => p.Name.Contains(text, StringComparison.OrdinalIgnoreCase)
                 || p.Category.Contains(text, StringComparison.OrdinalIgnoreCase))
        .ToList();

    public List<Product> LowStock(int threshold) => _products
        .Where(p => p.Stock <= threshold)
        .OrderBy(p => p.Stock)
        .ToList();

    public decimal TotalValue() => _products.Sum(p => p.Stock * p.Price);

    public Product? Find(int id) => _products.FirstOrDefault(p => p.Id == id);

    public Product Sell(int id, int quantity)
    {
        var product = Find(id) ?? throw new InvalidOperationException($"Product {id} was not found.");
        if (quantity <= 0) throw new InvalidOperationException("Quantity must be greater than zero.");
        if (quantity > product.Stock) throw new InvalidOperationException($"Only {product.Stock} left in stock.");

        product.Stock -= quantity;
        File.WriteAllText(_path, JsonSerializer.Serialize(_products, new JsonSerializerOptions { WriteIndented = true }));
        return product;
    }
}
