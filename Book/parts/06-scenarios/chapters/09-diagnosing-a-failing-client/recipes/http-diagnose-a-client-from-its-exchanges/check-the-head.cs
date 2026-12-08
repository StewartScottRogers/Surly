// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Four users' clients fetch a report through curl-mcp's curl tool, each with its own header settings; three get 400.
// For each one the agent waits for the exchange to end, reads the request head surl-mcp recorded and checks every
// header line against HTTP's rules for a field, then says which header is wrong. Run: dotnet run check-the-head.cs
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string here = Directory.GetCurrentDirectory();
await using McpClient surl = await McpClient.CreateAsync(new StdioClientTransport(new StdioClientTransportOptions
{
    Name = "surl-mcp", Command = "surl-mcp",
    EnvironmentVariables = new Dictionary<string, string?> { ["SURL_MCP_ROOT"] = here },
}));
await using McpClient curl = await McpClient.CreateAsync(new StdioClientTransport(new StdioClientTransportOptions
{
    Name = "curl-mcp", Command = "curl-mcp",
    EnvironmentVariables = new Dictionary<string, string?> { ["CURL_MCP_ROOT"] = here },
}));

// The stand-in: HTTP on a free port, serving the report from memory.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string> { ["report.csv"] = "id,total\n1,42\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string baseUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
long lastSequence = 0;

// Each user's client, with the headers its settings add. One curl call is one connection, so one exchange.
var users = new (string Name, string[] Headers)[]
{
    ("ann", ["-H", "X-Request ID: 7"]),
    ("bob", ["-H", "Content-Length: ten"]),
    ("cy", ["-H", "Content-Length: 5", "-H", "Content-Length: 6"]),
    ("dee", ["-H", "X-Request-Id: 7"]),
};
foreach ((string userName, string[] headerArguments) in users)
{
    await FetchReportAsync(userName, headerArguments);
    await DiagnoseLastExchangeAsync();
}

return 0;

async Task FetchReportAsync(string userName, string[] headerArguments)
{
    string[] arguments = ["-s", "-m", "10", .. headerArguments, baseUrl + "report.csv"];
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = arguments });
    string curlAnswerJson = ran.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement curlAnswer = JsonDocument.Parse(curlAnswerJson).RootElement;
    string body = curlAnswer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    Console.WriteLine($"{userName}'s client: curl exit {curlAnswer.GetProperty("exitCode")}, body {Quoted(body)}");
}

// The diagnosis: the exchange as surl recorded it, once it has ended (waited for at most 10 s).
async Task DiagnoseLastExchangeAsync()
{
    CallToolResult ended = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId, ["kinds"] = new[] { "exchange_ended" }, ["after_sequence"] = lastSequence, ["timeout_ms"] = 10000,
    });
    JsonElement endEvent = ended.StructuredContent!.Value.GetProperty("event");
    lastSequence = endEvent.GetProperty("sequence").GetInt64();
    long exchangeId = endEvent.GetProperty("exchange_id").GetInt64();

    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId, ["after_exchange_id"] = exchangeId - 1, ["max_exchanges"] = 1,
    });
    JsonElement chunks = recorded.StructuredContent!.Value.GetProperty("exchanges")[0].GetProperty("chunks");
    string received = JoinChunks(chunks, "received");
    string sent = JoinChunks(chunks, "sent");
    string statusLine = sent.Split("\r\n")[0];
    string[] requestHead = received.Split("\r\n\r\n")[0].Split("\r\n");
    List<string> problems = FindHeaderProblems(requestHead[1..]);
    Console.WriteLine($"  server answered: {statusLine}; {DescribeProblems(problems)}");
}

static string JoinChunks(JsonElement chunks, string direction)
{
    IEnumerable<string?> data = chunks.EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == direction)
        .Select(chunk => chunk.GetProperty("data").GetString());
    return string.Concat(data);
}

static string DescribeProblems(List<string> problems)
{
    if (problems.Count == 0)
    {
        return "every header is well formed";
    }

    return "wrong: " + string.Join("; ", problems);
}

// HTTP's rules for a header line (RFC 9110 section 5): the name is a token, the colon follows it at once, and a
// Content-Length is digits, given once or always the same.
static List<string> FindHeaderProblems(string[] headerLines)
{
    var problems = new List<string>();
    var contentLengths = new List<string>();
    foreach (string line in headerLines)
    {
        string? problem = FindLineProblem(line);
        if (problem is not null)
        {
            problems.Add(problem);
            continue;
        }

        int colon = line.IndexOf(':');
        string name = line[..colon];
        if (!name.Equals("Content-Length", StringComparison.OrdinalIgnoreCase))
        {
            continue;
        }

        string value = line[(colon + 1)..].Trim(' ', '\t');
        bool isNumberOfBytes = value.Length > 0 && value.All(char.IsAsciiDigit);
        if (!isNumberOfBytes)
        {
            problems.Add($"\"{line}\" is not a number of bytes");
        }
        contentLengths.Add(value);
    }

    bool hasConflictingLengths = contentLengths.Distinct().Count() > 1;
    if (hasConflictingLengths)
    {
        problems.Add($"Content-Length is given {contentLengths.Count} times with different values ({string.Join(", ", contentLengths)})");
    }
    return problems;
}

// The shape of a header line: a colon, no whitespace before it, and a name that is a token.
static string? FindLineProblem(string line)
{
    int colon = line.IndexOf(':');
    if (colon < 0)
    {
        return $"\"{line}\" has no colon";
    }

    string name = line[..colon];
    if (name is [.., ' ' or '\t'])
    {
        return $"\"{line}\" has whitespace before its colon";
    }

    bool isToken = name.Length > 0 && name.All(IsTokenCharacter);
    if (isToken)
    {
        return null;
    }

    IEnumerable<string> offendingCharacters = name
        .Where(character => !IsTokenCharacter(character))
        .Select(character => $"'{character}'");
    return $"\"{line}\" has a name that is not a token ({string.Join(", ", offendingCharacters)})";
}

static bool IsTokenCharacter(char character) =>
    char.IsAsciiLetterOrDigit(character) || "!#$%&'*+-.^_`|~".Contains(character);

static string Quoted(string text) => "\"" + text.Replace("\n", "\\n") + "\"";
