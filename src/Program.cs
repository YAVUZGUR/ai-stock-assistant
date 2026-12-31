using AiStockAssistant;

var model = Environment.GetEnvironmentVariable("LLM_MODEL");
var baseUrl = Environment.GetEnvironmentVariable("LLM_BASE_URL") ?? "http://localhost:11434/v1";
var apiKey = Environment.GetEnvironmentVariable("LLM_API_KEY");

if (string.IsNullOrWhiteSpace(model))
{
    Console.WriteLine("Set LLM_MODEL first. See README.md for setup steps.");
    return;
}

var repository = new StockRepository(Path.Combine(AppContext.BaseDirectory, "products.json"));
var tools = new StockTools(repository, question =>
{
    Console.Write($"{question} (y/n) ");
    return Console.ReadLine()?.Trim().ToLowerInvariant() == "y";
});

using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
var assistant = new Assistant(http, baseUrl, apiKey, model, tools);

Console.WriteLine("AI Stock Assistant. Ask a question, or type 'exit' to quit.");
while (true)
{
    Console.Write("\n> ");
    var question = Console.ReadLine();
    if (question is null || question.Trim().ToLowerInvariant() == "exit") break;
    if (string.IsNullOrWhiteSpace(question)) continue;

    try
    {
        Console.WriteLine(await assistant.AskAsync(question));
    }
    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
    {
        Console.WriteLine($"Could not reach the model: {ex.Message}");
    }
}
