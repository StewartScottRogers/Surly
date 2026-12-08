// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent serves two services' files from one surl-mcp server, one account each, lets each
// fetch with curl-mcp, and reads back from the server's events and exchanges who fetched what.
// Run: dotnet run who-fetched.cs [-- logins|by-account|nobody]
//   logins      every login the server judged, then what each account fetched (the default)
//   by-account  only the events get_events keeps for the account billing
//   nobody      get_events for an account no request named
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "logins";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// One server, one account per service, two files in memory.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["arguments"] = new[] { "--user", "billing:b1-secret", "--user", "search:s1-secret" },
    ["files"] = new Dictionary<string, string>
    {
        ["invoices.csv"] = "id,total\n1,40\n",
        ["index.html"] = "<p>search index</p>\n",
    },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

// Each service fetches as itself; each curl call is its own process, so its own connection.
Console.WriteLine($"billing GET /invoices.csv: {await FetchAsync("billing:b1-secret", "invoices.csv")}");
Console.WriteLine($"search GET /index.html: {await FetchAsync("search:s1-secret", "index.html")}");
Console.WriteLine($"search, wrong password, GET /invoices.csv: {await FetchAsync("search:guess", "invoices.csv")}");

await WaitForEveryExchangeToEndAsync();

switch (scenario)
{
    case "by-account":
        await PrintEventsForAccountAsync("billing");
        break;
    case "nobody":
        await PrintEventsForAccountAsync("nobody");
        break;
    default:
        await PrintLoginsAndWhatEachAccountFetchedAsync();
        break;
}

return 0;

async Task<McpClient> StartHostAsync(string command, string rootVariable)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = workingFolder },
    });
    return await McpClient.CreateAsync(transport);
}

// The server records an exchange's end a moment after curl has its answer: ask until every exchange
// that started has ended, for at most 10 s, before reading the record.
async Task WaitForEveryExchangeToEndAsync()
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (DateTime.UtcNow < deadline)
    {
        JsonElement exchangeEvents = await EventsAsync(new() { ["kinds"] = new[] { "exchange_started", "exchange_ended" } });
        List<string?> kinds = exchangeEvents
            .EnumerateArray()
            .Select(exchangeEvent => exchangeEvent.GetProperty("kind").GetString())
            .ToList();
        int startedCount = kinds.Count(kind => kind == "exchange_started");
        int endedCount = kinds.Count(kind => kind == "exchange_ended");
        if (startedCount == endedCount)
        {
            return;
        }

        await Task.Delay(100);
    }
}

// Every kept event that names the account or belongs to an exchange that judged a login for it.
async Task PrintEventsForAccountAsync(string account)
{
    JsonElement accountEvents = await EventsAsync(new() { ["account"] = account });
    foreach (JsonElement accountEvent in accountEvents.EnumerateArray())
    {
        Console.WriteLine($"{account}: exchange {accountEvent.GetProperty("exchange_id")} {accountEvent.GetProperty("kind")}");
    }

    Console.WriteLine($"{account}: end of events");
}

// Every login the server judged, then the request lines of each accepted login's exchange.
async Task PrintLoginsAndWhatEachAccountFetchedAsync()
{
    JsonElement logins = await EventsAsync(new() { ["kinds"] = new[] { "login_judged" } });
    foreach (JsonElement login in logins.EnumerateArray())
    {
        JsonElement exchangeId = login.GetProperty("exchange_id");
        JsonElement mechanism = login.GetProperty("mechanism");
        JsonElement account = login.GetProperty("account");
        string verdict = IsAccepted(login) ? "accepted" : "refused";
        Console.WriteLine($"exchange {exchangeId}: {mechanism} {account} {verdict}");
    }

    IEnumerable<JsonElement> acceptedLogins = logins.EnumerateArray().Where(IsAccepted);
    foreach (JsonElement login in acceptedLogins)
    {
        IEnumerable<string> fetchedPaths = await FetchedPathsAsync(login.GetProperty("exchange_id").GetInt64());
        Console.WriteLine($"{login.GetProperty("account")} fetched: {string.Join(", ", fetchedPaths)}");
    }
}

static bool IsAccepted(JsonElement login) => login.GetProperty("is_accepted").GetBoolean();

// get_exchanges for one exchange: the paths of the GET request lines the server received in it.
async Task<IEnumerable<string>> FetchedPathsAsync(long exchangeId)
{
    CallToolResult found = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["after_exchange_id"] = exchangeId - 1,
        ["max_exchanges"] = 1,
    });
    JsonElement exchange = found.StructuredContent!.Value.GetProperty("exchanges")[0];
    return exchange
        .GetProperty("chunks")
        .EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
        .SelectMany(chunk => chunk.GetProperty("data").GetString()!.Split("\r\n"))
        .Where(line => line.StartsWith("GET "))
        .Select(requestLine => requestLine.Split(' ')[1])
        .Distinct()
        .ToList();
}

// curl-mcp's curl tool: a Digest login; -w prints the status code after the body.
async Task<string> FetchAsync(string login, string path)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "--digest", "-u", login, "-w", "%{http_code}", serverUrl + path },
    });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    string output = answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string statusCode = output[^3..];
    return statusCode;
}

// surl-mcp's get_events for this server, with the given filters: the events list.
async Task<JsonElement> EventsAsync(Dictionary<string, object?> filters)
{
    filters["server_id"] = serverId;
    CallToolResult result = await surl.CallToolAsync("get_events", filters);
    return result.StructuredContent!.Value.GetProperty("events").Clone();
}
