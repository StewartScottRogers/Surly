// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent checks a ported client: the old curl command line and the new field-based request are
// both sent to one surl-mcp server, and the requests it recorded are compared. Run: dotnet run program.cs -- <case>
//   solution  the port forgets three headers; the agent finds them and sends the port again
//   body      the port also sends its body with a newline the command line did not
//   no-agent  the port leaves the user agent out
//   no-method the port leaves the method out
//   plain     a port of a plain command line, which matches from the start
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "solution";
bool isPlainCommandLine = scenario == "plain";
bool doesPortSendUserAgent = scenario != "no-agent";
bool doesPortSendMethod = scenario != "no-method";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The server that records what both clients send.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["arguments"] = new[] { "--allow-anonymous", "--allow-uploads" },
    ["files"] = new Dictionary<string, string> { ["report.txt"] = "report ready\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

// The old client: a curl command line. The new client: the same request as fields.
string[] oldCommandLine = isPlainCommandLine
    ? ["-s", "-A", "nightly/2", "-H", "Accept: application/json", "-H", "X-Api-Key: k1", "-o", "old.out", serverUrl + "report.txt"]
    : ["-s", "--compressed", "-u", "deploy:secret", "-e", "https://app.example/", "-A", "nightly/2",
       "-H", "Accept: application/json", "-H", "X-Api-Key: k1", "-d", "a=1", "-o", "old.out", serverUrl + "in.txt"];
await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = oldCommandLine });
string oldRequest = await ReadRecordedRequestAsync(1);

var portHeaders = new List<(string Name, string Value)> { ("Accept", "application/json"), ("X-Api-Key", "k1") };
string portPath = isPlainCommandLine ? "report.txt" : "in.txt";
string portBody = scenario == "body" ? "a=1\n" : "a=1";
await SendPortAsync(portHeaders);
string firstPortRequest = await ReadRecordedRequestAsync(2);
Console.WriteLine($"port, first try: {DescribeDifferences(oldRequest, firstPortRequest)}");

if (isPlainCommandLine)
{
    return 0;
}

// The agent copies what the record shows the old client sent and the port did not, then sends again.
List<(string Name, string Value)> portHeadersSent = ParseHeaders(firstPortRequest);
List<(string Name, string Value)> forgottenHeaders = ParseHeaders(oldRequest)
    .Where(oldHeader => !portHeadersSent.Any(sent => IsSameName(sent.Name, oldHeader.Name)))
    .ToList();
portHeaders.AddRange(forgottenHeaders);
await SendPortAsync(portHeaders);
string secondPortRequest = await ReadRecordedRequestAsync(3);
Console.WriteLine($"port, second try: {DescribeDifferences(oldRequest, secondPortRequest)}");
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

// The port: the same request as fields, through curl-mcp's transfer. -d makes a POST, so the port says POST.
async Task SendPortAsync(List<(string Name, string Value)> headers)
{
    JsonNode[] headerFields = headers
        .Select(header => (JsonNode)new JsonObject { ["name"] = header.Name, ["value"] = header.Value })
        .ToArray();
    var transferArguments = new Dictionary<string, object?>
    {
        ["url"] = serverUrl + portPath,
        ["headers"] = new JsonArray(headerFields),
    };
    if (doesPortSendUserAgent)
    {
        transferArguments["userAgent"] = "nightly/2";
    }

    bool doesPortSendBody = !isPlainCommandLine;
    if (doesPortSendBody && doesPortSendMethod)
    {
        transferArguments["method"] = "POST";
    }

    if (doesPortSendBody)
    {
        transferArguments["body"] = new Dictionary<string, object?> { ["content"] = portBody, ["isBase64"] = false };
    }

    await curl.CallToolAsync("transfer", transferArguments);
}

// The nth exchange the server recorded: its request line, headers and body as received.
async Task<string> ReadRecordedRequestAsync(int exchangeNumber)
{
    await WaitForEndedExchangesAsync(exchangeNumber);
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    JsonElement exchange = recorded.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .First(candidate => candidate.GetProperty("exchange_id").GetInt64() == exchangeNumber);
    IEnumerable<string?> receivedData = exchange
        .GetProperty("chunks")
        .EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
        .Select(chunk => chunk.GetProperty("data").GetString());
    return string.Concat(receivedData);
}

// An exchange ends a moment after the client has its answer: wait for this many of them, for at most 10 s.
async Task WaitForEndedExchangesAsync(int count)
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (DateTime.UtcNow < deadline)
    {
        CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["kinds"] = new[] { "exchange_ended" },
        });
        int endedCount = events.StructuredContent!.Value.GetProperty("events").GetArrayLength();
        if (endedCount >= count)
        {
            return;
        }

        await Task.Delay(100);
    }
}

// A request's headers, in order, without the request line, the blank line and the body.
static List<(string Name, string Value)> ParseHeaders(string request)
{
    string head = request.Split("\r\n\r\n")[0];
    return head
        .Split("\r\n")
        .Skip(1)
        .Select(ParseHeader)
        .ToList();
}

static (string Name, string Value) ParseHeader(string line)
{
    int colon = line.IndexOf(':');
    return (line[..colon], line[(colon + 1)..].Trim());
}

static bool IsSameName(string first, string second) => string.Equals(first, second, StringComparison.OrdinalIgnoreCase);

static string RequestLine(string request) => request.Split("\r\n")[0];

static string Body(string request) => request.Split("\r\n\r\n", 2)[1];

// What differs between two recorded requests; Host is the same server and is left out.
static string DescribeDifferences(string oldRequest, string portRequest)
{
    var differences = new List<string>();
    if (RequestLine(oldRequest) != RequestLine(portRequest))
    {
        differences.Add("request line");
    }

    List<(string Name, string Value)> oldHeaders = HeadersButHost(oldRequest);
    List<(string Name, string Value)> portHeaders = HeadersButHost(portRequest);
    differences.AddRange(oldHeaders
        .Where(header => !HasHeaderNamed(portHeaders, header.Name))
        .Select(header => $"only the old client sent {header.Name}"));
    differences.AddRange(portHeaders
        .Where(header => !HasHeaderNamed(oldHeaders, header.Name))
        .Select(header => $"only the port sent {header.Name}"));
    differences.AddRange(oldHeaders
        .Where(header => portHeaders.Any(portHeader => IsSameName(portHeader.Name, header.Name) && portHeader.Value != header.Value))
        .Select(header => $"{header.Name} differs: old {header.Value}, port {ValueOf(portHeaders, header.Name)}"));

    if (Body(oldRequest) != Body(portRequest))
    {
        differences.Add("body");
    }

    return differences.Count == 0 ? "the two requests match" : string.Join("; ", differences);
}

static List<(string Name, string Value)> HeadersButHost(string request)
{
    return ParseHeaders(request)
        .Where(header => !IsSameName(header.Name, "Host"))
        .ToList();
}

static bool HasHeaderNamed(List<(string Name, string Value)> headers, string name) =>
    headers.Any(header => IsSameName(header.Name, name));

static string ValueOf(List<(string Name, string Value)> headers, string name) =>
    headers.First(header => IsSameName(header.Name, name)).Value;
