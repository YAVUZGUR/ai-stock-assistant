# AI Stock Assistant

A C# console app that answers questions about stock in plain language. A large language model (LLM) decides which function to call, and the C# code does the actual work.

It builds on the idea of my [Stock Management System](https://github.com/YAVUZGUR/stock-management-system).

```text
> What is running low?
Webcam is the lowest: 3 left in stock.

> Sell 2 webcams
Sell 2 x Webcam? (y/n) y
Done. 1 webcam is left.
```

*Example session. The exact wording depends on the model.*

## How it works

1. The question is sent to the model together with a list of available functions.
2. The model replies with the function it wants to use, such as `low_stock`.
3. The app runs that function on the stock data and sends the result back.
4. The model writes the final answer from the real data.

The model never touches the data directly. Every sale is checked against the stock and has to be confirmed by the user.

| File | Role |
| --- | --- |
| `src/Assistant.cs` | Talks to the model and runs the function-calling loop |
| `src/StockTools.cs` | Defines the functions the model can use |
| `src/StockRepository.cs` | Reads and writes the stock data (JSON) |
| `src/Program.cs` | Console interface |

## Run it

You need the [.NET 8 SDK](https://dotnet.microsoft.com/download) and any OpenAI-compatible API with tool calling. By default the app looks for a local [Ollama](https://ollama.com) server.

PowerShell:

```powershell
$env:LLM_MODEL = "your-model-name"

# Only for a hosted API:
$env:LLM_BASE_URL = "https://your-provider/v1"
$env:LLM_API_KEY  = "your-key"

dotnet run --project src
```

The API key is read from an environment variable and is never stored in the code.

## Tests

```powershell
dotnet run --project tests
```

The tests use a fake model, so they need no API key.

## Next steps

- Replace the JSON file with SQL Server
- Add sales history and reports
