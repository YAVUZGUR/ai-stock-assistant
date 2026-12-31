using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using AiStockAssistant;

// Small test runner without extra packages. The model is replaced by a fake
// HTTP handler, so the tests need no API key or internet connection.

int failed = 0;
void Check(string name, bool ok)
{
    Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {name}");
    if (!ok) failed++;
}

string NewFile()
{
    var path = Path.GetTempFileName();
    File.WriteAllText(path, """
    [ { "Id": 1, "Name": "Mouse", "Category": "Computer", "Stock": 5, "Price": 100 },
      { "Id": 2, "Name": "Webcam", "Category": "Accessory", "Stock": 2, "Price": 50 } ]
    """);
    return path;
}

var path = NewFile();
var repo = new StockRepository(path);
Check("search ignores case", repo.Search("mou").Single().Id == 1);
Check("low stock uses the threshold", repo.LowStock(2).Single().Id == 2);
Check("total value", repo.TotalValue() == 600m);

var approve = new StockTools(repo, _ => true);
approve.Run("sell_product", """{"id":1,"quantity":2}""");
Check("confirmed sale is saved to the file", new StockRepository(path).Find(1)!.Stock == 3);
Check("cannot sell more than the stock", approve.Run("sell_product", """{"id":1,"quantity":99}""").Contains("error"));
Check("negative quantity is rejected", approve.Run("sell_product", """{"id":1,"quantity":-5}""").Contains("error"));

var reject = new StockTools(repo, _ => false);
reject.Run("sell_product", """{"id":1,"quantity":1}""");
Check("rejected sale changes nothing", repo.Find(1)!.Stock == 3);
Check("bad arguments return an error", reject.Run("low_stock", "{}").Contains("error"));
Check("unknown tool returns an error", reject.Run("nope", "{}").Contains("Unknown tool"));

var fake = new FakeModel(
    """{"choices":[{"message":{"role":"assistant","content":null,"tool_calls":[{"id":"c1","type":"function","function":{"name":"low_stock","arguments":"{\"threshold\":2}"}}]}}]}""",
    """{"choices":[{"message":{"role":"assistant","content":"Webcam is low: 2 left."}}]}""");
var assistant = new Assistant(new HttpClient(fake), "http://fake/v1", "key", "test-model", reject);
var answer = await assistant.AskAsync("What is running low?");
var last = JsonNode.Parse(fake.Requests[1])!["messages"]!.AsArray().Last()!;
Check("assistant returns the final answer", answer == "Webcam is low: 2 left.");
Check("tool result is sent back to the model",
    last["role"]!.GetValue<string>() == "tool" && last["content"]!.GetValue<string>().Contains("Webcam"));

Console.WriteLine(failed == 0 ? "\nAll tests passed." : $"\n{failed} test(s) failed.");
return failed;

class FakeModel(params string[] replies) : HttpMessageHandler
{
    public List<string> Requests { get; } = new();

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        Requests.Add(await request.Content!.ReadAsStringAsync(token));
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(replies[Requests.Count - 1], Encoding.UTF8, "application/json")
        };
    }
}
