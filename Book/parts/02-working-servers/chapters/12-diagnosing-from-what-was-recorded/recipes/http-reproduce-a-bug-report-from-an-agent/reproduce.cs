// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent reproduces a user's bug report: it takes the user's request from get_exchanges on the
// server the user reached, replays it with the curl tool against a fresh server holding the same
// files, compares the answers, and then drops one header at a time to find the one that matters.
// Run: dotnet run reproduce.cs -- <case>
//   cut      the user's download stopped short (the default)
//   head     the same, then the replayed request head beside the reported one
//   state    the user got 404 for a file that had been deleted on that server
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "cut";
bool shouldDeleteTheReportFirst = scenario == "state";
IEnumerable<string> reportRows = Enumerable.Range(1, 40).Select(storeNumber => $"store-{storeNumber:D2},{1000 + storeNumber}\n");
string report = "region,total\n" + string.Concat(reportRows);

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The server the user reached, and what the user's app sent it.
StartedServer userServer = await StartServerAsync();
if (shouldDeleteTheReportFirst)
{
    await surl.CallToolAsync("delete_file", new Dictionary<string, object?>
    {
        ["server_id"] = userServer.Id,
        ["path"] = "/report.csv",
    });
}

string[] appArguments = shouldDeleteTheReportFirst
    ? ["-A", "shop/2.1"]
    : ["-A", "shop/2.1", "-H", "X-App-Build: 2.1.7", "-H", "Range: bytes=0-99"];
Console.WriteLine($"the user's app: {await CurlAsync([.. appArguments, userServer.Url + "report.csv"])}");

// The agent's work. 1: the user's request and the server's answer, from the record.
JsonElement[] userChunks = await ChunksOfLastExchangeAsync(userServer.Id);
string[] reportedHeadLines = HeadLinesOf(userChunks);
string[] requestLine = reportedHeadLines[0].Split(' ');
List<string> reportedHeaders = WithoutHost(reportedHeadLines.Skip(1));
string answerSent = string.Concat(DataOf(userChunks, "sent"));
string reportedStatus = answerSent.Split("\r\n")[0].Split(' ')[1];
Console.WriteLine($"recorded: {reportedHeadLines[0]} with {reportedHeaders.Count} headers besides Host; answered {reportedStatus}");

// 2: replay it, every header as the user sent it, against a fresh server with the same files.
StartedServer freshServer = await StartServerAsync();
string replayed = await ReplayAsync(reportedHeaders);
Console.WriteLine($"replayed on a fresh server: {replayed}");
bool isReproduced = HasReportedStatus(replayed);
PrintWhetherReproduced(replayed, isReproduced);

if (scenario == "head")
{
    await PrintReplayedHeadBesideReportedAsync();
    return 0;
}

if (!isReproduced)
{
    return 1;
}

// 3: it reproduced, so drop one header at a time; the ones whose absence changes the answer matter.
foreach (string header in reportedHeaders)
{
    List<string> otherHeaders = reportedHeaders
        .Where(otherHeader => otherHeader != header)
        .ToList();
    string answerWithout = await ReplayAsync(otherHeaders);
    if (!HasReportedStatus(answerWithout))
    {
        Console.WriteLine($"without {header}: {answerWithout}; the answer turns on it");
    }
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

bool HasReportedStatus(string curlAnswer)
{
    return curlAnswer.StartsWith(reportedStatus + " ");
}

void PrintWhetherReproduced(string replayed, bool isReproduced)
{
    if (isReproduced)
    {
        Console.WriteLine($"reproduced: {reportedStatus} both times");
        return;
    }

    string replayedStatus = replayed.Split(' ')[0];
    Console.WriteLine($"not reproduced: {reportedStatus} for the user, {replayedStatus} here; the answer depends on the server's state, not the request");
}

// The replayed request head, beside the reported one: equal but for Host.
async Task PrintReplayedHeadBesideReportedAsync()
{
    JsonElement[] replayChunks = await ChunksOfLastExchangeAsync(freshServer.Id);
    List<string> replayedLines = WithoutHost(HeadLinesOf(replayChunks));
    List<string> reportedLines = WithoutHost(reportedHeadLines);
    Console.WriteLine($"replayed head equals the reported one but for Host: {replayedLines.SequenceEqual(reportedLines)}");
    replayedLines.ForEach(line => Console.WriteLine($"  {line}"));
}

// A server on a free port holding the report, as the user's server did.
async Task<StartedServer> StartServerAsync()
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = new Dictionary<string, string> { ["report.csv"] = report },
    });
    JsonElement startedServer = started.StructuredContent!.Value;
    string serverId = startedServer.GetProperty("server_id").GetString()!;
    string boundUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
    return new StartedServer(serverId, boundUrl);
}

async Task<JsonElement[]> ChunksOfLastExchangeAsync(string serverId)
{
    CallToolResult got = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["scheme"] = "http",
    });
    JsonElement lastExchange = got.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .Last();
    return lastExchange
        .GetProperty("chunks")
        .EnumerateArray()
        .ToArray();
}

IEnumerable<string?> DataOf(JsonElement[] chunks, string direction)
{
    return chunks
        .Where(chunk => chunk.GetProperty("direction").GetString() == direction)
        .Select(chunk => chunk.GetProperty("data").GetString());
}

// The request head is the first chunk received, up to the blank line that ends it.
string[] HeadLinesOf(JsonElement[] chunks)
{
    string head = DataOf(chunks, "received").First()!;
    int headEnd = head.IndexOf("\r\n\r\n", StringComparison.Ordinal);
    return head[..headEnd].Split("\r\n");
}

List<string> WithoutHost(IEnumerable<string> lines)
{
    return lines
        .Where(line => !line.StartsWith("Host:", StringComparison.OrdinalIgnoreCase))
        .ToList();
}

// The request again: the method, the target and each header but Host, with -H, on the fresh server.
Task<string> ReplayAsync(List<string> headers)
{
    string method = requestLine[0];
    string target = requestLine[1];
    List<string> curlArguments = method == "GET" ? [] : ["-X", method];
    foreach (string header in headers)
    {
        curlArguments.AddRange(["-H", header]);
    }

    curlArguments.Add(freshServer.Url.TrimEnd('/') + target);
    return CurlAsync([.. curlArguments]);
}

// The curl tool: the status and the bytes received.
async Task<string> CurlAsync(string[] curlArguments)
{
    string[] reportingArguments = ["-s", "-S", "--max-time", "10", "-o", "body.out", "-w", "%{http_code} %{size_download} bytes"];
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = reportingArguments.Concat(curlArguments).ToArray(),
    });
    string answerText = ran.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    return answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString()!.Trim();
}

// A server started with start_server: its server_id and its bound URL.
record StartedServer(string Id, string Url);
