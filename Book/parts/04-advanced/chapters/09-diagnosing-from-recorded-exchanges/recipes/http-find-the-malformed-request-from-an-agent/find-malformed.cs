// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Several clients, each naming itself in User-Agent, use one surl-mcp server; one sends a request
// the server refuses. The agent reads get_exchanges, finds the refused request, names the client
// from the request's own bytes, and points at the line that makes it malformed.
// Run: dotnet run find-malformed.cs
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string> { ["stock.csv"] = "sku,count\nA1,4\n", ["prices.csv"] = "sku,price\nA1,9.50\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string httpUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

// The clients: each a curl tool call that names itself with -A. Inventory adds an API key header
// with a space before the colon; reports asks for a file the server does not have.
ClientRequest[] clientRequests =
[
    new("billing/1.4", [], "prices.csv"),
    new("inventory/2.0", ["-H", "X-Api-Key : k-7731"], "stock.csv"),
    new("reports/3.1", [], "summary.csv"),
    new("billing/1.4", [], "stock.csv"),
];
foreach (ClientRequest clientRequest in clientRequests)
{
    await RunClientAsync(clientRequest);
}

bool hasRecordEnded = await WaitForEveryExchangeToEndAsync();
if (!hasRecordEnded)
{
    Console.WriteLine("the exchanges did not end within 10 s");
    return 1;
}

int malformedCount = await PrintRefusedRequestsAndCountMalformedAsync();
Console.WriteLine($"malformed requests: {malformedCount}");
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

async Task RunClientAsync(ClientRequest clientRequest)
{
    string[] curlArguments =
    [
        "-s", "--max-time", "30", "-A", clientRequest.UserAgent, .. clientRequest.ExtraArguments,
        "-o", "out.txt", "-w", "%{http_code}", httpUrl + clientRequest.Path,
    ];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    string statusCode = answer.GetProperty("standardOutput").GetProperty("content").GetString()!.Trim();
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    Console.WriteLine($"{clientRequest.UserAgent} /{clientRequest.Path}: {statusCode}, exitCode {exitCode}");
}

// Wait, at most 10 s, until every exchange that started has ended, so the record is whole.
async Task<bool> WaitForEveryExchangeToEndAsync()
{
    Stopwatch clock = Stopwatch.StartNew();
    while (await CountEventsAsync("exchange_ended") < await CountEventsAsync("exchange_started"))
    {
        if (clock.Elapsed > TimeSpan.FromSeconds(10))
        {
            return false;
        }

        await Task.Delay(100);
    }

    return true;
}

async Task<int> CountEventsAsync(string kind)
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?> { ["server_id"] = serverId, ["kinds"] = new[] { kind } });
    return events.StructuredContent!.Value.GetProperty("events").GetArrayLength();
}

// Walk every exchange's chunks: a received chunk is a request head, the sent chunk after it is its answer.
async Task<int> PrintRefusedRequestsAndCountMalformedAsync()
{
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    JsonElement exchanges = recorded.StructuredContent!.Value.GetProperty("exchanges");

    int malformedCount = 0;
    foreach (JsonElement exchange in exchanges.EnumerateArray())
    {
        foreach (AnsweredRequest answered in AnsweredRequestsIn(exchange))
        {
            List<HeaderLine> malformedLines = MalformedHeaderLinesOf(answered.RequestLines);
            if (answered.IsRefused)
            {
                PrintRefusedRequest(exchange, answered, malformedLines);
            }

            if (malformedLines.Count > 0)
            {
                malformedCount++;
            }
        }
    }

    return malformedCount;
}

static IEnumerable<AnsweredRequest> AnsweredRequestsIn(JsonElement exchange)
{
    string[] requestLines = [];
    foreach (JsonElement chunk in exchange.GetProperty("chunks").EnumerateArray())
    {
        string data = chunk.GetProperty("data").GetString()!;
        bool isFromClient = chunk.GetProperty("direction").GetString() == "received";
        if (isFromClient)
        {
            requestLines = data
                .Split("\r\n")
                .TakeWhile(line => line.Length > 0)
                .ToArray();
            continue;
        }

        bool isAnswerHead = data.StartsWith("HTTP/1.1 ", StringComparison.Ordinal);
        bool hasRequest = requestLines.Length > 0;
        if (!isAnswerHead || !hasRequest)
        {
            continue;
        }

        int status = int.Parse(data.Split(' ')[1]);
        yield return new AnsweredRequest(requestLines, status);
        requestLines = [];
    }
}

static void PrintRefusedRequest(JsonElement exchange, AnsweredRequest answered, List<HeaderLine> malformedLines)
{
    string requestLine = answered.RequestLines[0];
    Console.WriteLine($"exchange {exchange.GetProperty("exchange_id")}: {requestLine} from {UserAgentOf(answered.RequestLines)}, answered {answered.Status}");

    if (malformedLines.Count == 0)
    {
        Console.WriteLine("  every header line is well formed");
        return;
    }

    IEnumerable<string> findings = malformedLines
        .Select(header => $"  line {header.Number} is malformed: \"{header.Text}\", its field name \"{header.FieldName}\" is not a token");
    Console.WriteLine(string.Join("\n", findings));
}

static string UserAgentOf(string[] requestLines)
{
    string? userAgentLine = requestLines.FirstOrDefault(line => line.StartsWith("User-Agent:", StringComparison.OrdinalIgnoreCase));
    if (userAgentLine is null)
    {
        return "(no User-Agent)";
    }

    return userAgentLine.Split(':', 2)[1].Trim();
}

// Every line after the request line is a header line; line numbers count the request line as 1.
static List<HeaderLine> MalformedHeaderLinesOf(string[] requestLines)
{
    return requestLines
        .Skip(1)
        .Select((text, index) => new HeaderLine(text, index + 2))
        .Where(header => !header.IsWellFormed)
        .ToList();
}

// One client: the name it gives in User-Agent, any extra curl words, and the path it asks for.
record ClientRequest(string UserAgent, string[] ExtraArguments, string Path);

// A request head, by its lines, and the status of the answer the server sent to it.
record AnsweredRequest(string[] RequestLines, int Status)
{
    public bool IsRefused => Status >= 400;
}

record HeaderLine(string Text, int Number)
{
    // A field name is a token: letters, digits and !#$%&'*+-.^_`|~ only, nothing else, no spaces.
    private const string TokenPunctuation = "!#$%&'*+-.^_`|~";

    public bool HasColon => Text.Contains(':');

    public string FieldName => Text[..Text.IndexOf(':')];

    public bool IsWellFormed => HasColon && IsToken(FieldName);

    private static bool IsToken(string name)
    {
        bool isEmpty = name.Length == 0;
        if (isEmpty)
        {
            return false;
        }

        return name.All(c => char.IsAsciiLetterOrDigit(c) || TokenPunctuation.Contains(c));
    }
}
