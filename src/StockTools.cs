using System.Text.Json;
using System.Text.Json.Nodes;

namespace AiStockAssistant;

/// <summary>
/// The functions the language model may call. The model only chooses a function
/// and its arguments; all real work happens in this class.
/// </summary>
public class StockTools
{
    private readonly StockRepository _repository;
    private readonly Func<string, bool> _confirm;

    public StockTools(StockRepository repository, Func<string, bool> confirm)
    {
        _repository = repository;
        _confirm = confirm;
    }

    public static JsonArray Definitions() => JsonNode.Parse("""
    [
      { "type": "function", "function": {
          "name": "search_products",
          "description": "Find products by name or category. Use an empty text to list everything.",
          "parameters": { "type": "object",
            "properties": { "text": { "type": "string" } },
            "required": ["text"] } } },
      { "type": "function", "function": {
          "name": "low_stock",
          "description": "List products whose stock is at or below a threshold.",
          "parameters": { "type": "object",
            "properties": { "threshold": { "type": "integer" } },
            "required": ["threshold"] } } },
      { "type": "function", "function": {
          "name": "total_value",
          "description": "Get the total value of all stock (stock x price).",
          "parameters": { "type": "object", "properties": {} } } },
      { "type": "function", "function": {
          "name": "sell_product",
          "description": "Record a sale and decrease the stock. The user is asked to confirm.",
          "parameters": { "type": "object",
            "properties": { "id": { "type": "integer" }, "quantity": { "type": "integer" } },
            "required": ["id", "quantity"] } } }
    ]
    """)!.AsArray();

    /// <summary>Runs a tool and returns JSON. Errors are returned to the model instead of crashing the app.</summary>
    public string Run(string name, string argumentsJson)
    {
        try
        {
            var args = JsonNode.Parse(string.IsNullOrWhiteSpace(argumentsJson) ? "{}" : argumentsJson)!;
            object result = name switch
            {
                "search_products" => _repository.Search(args["text"]!.GetValue<string>()),
                "low_stock" => _repository.LowStock(args["threshold"]!.GetValue<int>()),
                "total_value" => new { total = _repository.TotalValue() },
                "sell_product" => Sell(args["id"]!.GetValue<int>(), args["quantity"]!.GetValue<int>()),
                _ => new { error = $"Unknown tool: {name}" }
            };
            return JsonSerializer.Serialize(result);
        }
        catch (Exception ex)
        {
            return JsonSerializer.Serialize(new { error = ex.Message });
        }
    }

    private object Sell(int id, int quantity)
    {
        var product = _repository.Find(id);
        if (product is null) return new { error = $"Product {id} was not found." };
        if (!_confirm($"Sell {quantity} x {product.Name}?")) return new { cancelled = true };
        return _repository.Sell(id, quantity);
    }
}
