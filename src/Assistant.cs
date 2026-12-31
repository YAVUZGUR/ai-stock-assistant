using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;

namespace AiStockAssistant;

/// <summary>
/// Sends the conversation to an OpenAI-compatible chat API and runs the tools
/// the model asks for until it gives a final answer.
/// </summary>
public class Assistant
{
    private const int MaxSteps = 6;

    private readonly HttpClient _http;
    private readonly string _model;
    private readonly StockTools _tools;
    private readonly JsonArray _messages = new();

    public Assistant(HttpClient http, string baseUrl, string? apiKey, string model, StockTools tools)
    {
        _http = http;
        _http.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
        if (!string.IsNullOrWhiteSpace(apiKey))
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        _model = model;
        _tools = tools;
        _messages.Add(Message("system",
            "You are a stock assistant for a small shop. Always use the tools to read or change stock " +
            "and never invent products or numbers. Answer briefly, in the user's language."));
    }

    public async Task<string> AskAsync(string question)
    {
        _messages.Add(Message("user", question));

        for (int step = 0; step < MaxSteps; step++)
        {
            var reply = await SendAsync();
            _messages.Add(reply.DeepClone());

            if (reply["tool_calls"] is not JsonArray { Count: > 0 } calls)
                return reply["content"]?.GetValue<string>() ?? "";

            foreach (var call in calls)
            {
                var function = call!["function"]!;
                var output = _tools.Run(
                    function["name"]!.GetValue<string>(),
                    function["arguments"]?.GetValue<string>() ?? "{}");

                _messages.Add(new JsonObject
                {
                    ["role"] = "tool",
                    ["tool_call_id"] = call["id"]!.GetValue<string>(),
                    ["content"] = output
                });
            }
        }

        return "I could not finish this request. Please try asking in a simpler way.";
    }

    private async Task<JsonNode> SendAsync()
    {
        var body = new JsonObject
        {
            ["model"] = _model,
            ["messages"] = _messages.DeepClone(),
            ["tools"] = StockTools.Definitions()
        };

        using var content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
        using var response = await _http.PostAsync("chat/completions", content);
        var text = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"The model API returned {(int)response.StatusCode}: {text}");

        return JsonNode.Parse(text)!["choices"]![0]!["message"]!;
    }

    private static JsonObject Message(string role, string content) =>
        new() { ["role"] = role, ["content"] = content };
}
