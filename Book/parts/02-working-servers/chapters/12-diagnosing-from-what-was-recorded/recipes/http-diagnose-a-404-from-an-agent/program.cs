// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A client says it got a 404. An agent reads the request lines in the server's recorded exchanges,
// compares each path with what list_files says is in the store, and says whether the file is
// missing or the path is wrong. Run: dotnet run program.cs -- <case>
//   solution   two clients fail, one succeeds: the agent diagnoses both failures
//   case-only  a path that differs from a real one only in case
//   deleted    a file that was there and was removed
//   folder     a request for a folder
//   no-404     every request was answered: nothing to diagnose
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "solution";
bool shouldDeleteBetweenRequests = scenario == "deleted";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The server under test, holding the reports a client is meant to fetch.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string>
    {
        ["reports/2026/summary.txt"] = "all green\n",
        ["reports/readme.txt"] = "Reports live here.\n",
    },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string httpUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

// The clients: what they ask for is all the agent is told, and only that some of it was a 404.
string[] requestedPaths = scenario switch
{
    "case-only" => ["Reports/2026/summary.txt"],
    "deleted" => ["reports/2026/summary.txt", "reports/2026/summary.txt"],
    "folder" => ["reports/2026"],
    "no-404" => ["reports/2026/summary.txt", "reports/readme.txt"],
    _ => ["report/summary.txt", "reports/2026/summary.txt", "reports/2026/q3.txt"],
};
foreach (string path in requestedPaths)
{
    await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = httpUrl + path });
    if (shouldDeleteBetweenRequests)
    {
        // Between the two requests the test removes the file, as the agent's own tool call.
        await surl.CallToolAsync("delete_file", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["path"] = "/reports/2026/summary.txt",
        });
    }
}

await WaitForEveryExchangeToEndAsync(requestedPaths.Length);
List<AnsweredRequest> answeredRequests = await RecordedRequestsAsync();

int notFoundCount = 0;
foreach (AnsweredRequest request in answeredRequests.Where(request => request.Status == "404"))
{
    notFoundCount++;
    Console.WriteLine($"404 for {request.Path}");
    Console.WriteLine("  " + await DiagnoseAsync(request.Path));
}

if (shouldDeleteBetweenRequests)
{
    IEnumerable<string> statuses = answeredRequests.Select(request => request.Status);
    Console.WriteLine("answers for that path: " + string.Join(" then ", statuses));
}

if (notFoundCount == 0)
{
    Console.WriteLine($"no 404 in {answeredRequests.Count} recorded requests");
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

// The server records an exchange a moment after the client has its answer: ask until every exchange
// that started has ended, for at most 10 s, before reading the record.
async Task WaitForEveryExchangeToEndAsync(int expectedExchangeCount)
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (DateTime.UtcNow < deadline)
    {
        List<string?> eventKinds = await ExchangeEventKindsAsync();
        int startedCount = eventKinds.Count(kind => kind == "exchange_started");
        int endedCount = eventKinds.Count(kind => kind == "exchange_ended");
        bool hasEveryExchangeEnded = startedCount == expectedExchangeCount && endedCount == expectedExchangeCount;
        if (hasEveryExchangeEnded)
        {
            return;
        }

        await Task.Delay(100);
    }
}

// The record: the request lines the server received, paired in order with the status lines it sent.
async Task<List<AnsweredRequest>> RecordedRequestsAsync()
{
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    JsonElement exchanges = recorded.StructuredContent!.Value.GetProperty("exchanges");
    return exchanges
        .EnumerateArray()
        .SelectMany(AnsweredRequestsIn)
        .ToList();
}

IEnumerable<AnsweredRequest> AnsweredRequestsIn(JsonElement exchange)
{
    MatchCollection requestLines = Regex.Matches(JoinedChunks(exchange, "received"), @"^[A-Z]+ (\S+) HTTP/1\.1", RegexOptions.Multiline);
    MatchCollection statusLines = Regex.Matches(JoinedChunks(exchange, "sent"), @"^HTTP/1\.1 (\d{3})", RegexOptions.Multiline);
    int pairCount = Math.Min(requestLines.Count, statusLines.Count);
    for (int index = 0; index < pairCount; index++)
    {
        yield return new AnsweredRequest(requestLines[index].Groups[1].Value, statusLines[index].Groups[1].Value);
    }
}

string JoinedChunks(JsonElement exchange, string direction)
{
    IEnumerable<string?> data = exchange
        .GetProperty("chunks")
        .EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == direction)
        .Select(chunk => chunk.GetProperty("data").GetString());
    return string.Concat(data);
}

// Walk the path from the root. A folder that is not there makes the path wrong; if every folder is
// there, the file is the one thing missing.
async Task<string> DiagnoseAsync(string path)
{
    string[] segments = path.Trim('/').Split('/');
    string folder = "";
    for (int index = 0; index < segments.Length; index++)
    {
        string folderToList = folder == "" ? "/" : folder;
        string[] names = await NamesInAsync(folderToList);
        string wantedName = segments[index];
        if (names.Contains(wantedName, StringComparer.Ordinal))
        {
            folder += "/" + wantedName;
            continue;
        }

        bool isLastSegment = index == segments.Length - 1;
        return DescribeMissingName(folderToList, names, wantedName, isLastSegment);
    }

    return "the path names something that is there, a folder, which a request for a file does not take";
}

string DescribeMissingName(string folder, string[] names, string wantedName, bool isLastSegment)
{
    string folderContents = names.Length == 0 ? "nothing" : string.Join(", ", names);
    string? nameDifferingInCase = names.FirstOrDefault(name => string.Equals(name, wantedName, StringComparison.OrdinalIgnoreCase));
    string likeness = nameDifferingInCase is null ? "" : $", which differs from {nameDifferingInCase} only in case";

    if (isLastSegment)
    {
        return $"the file is missing: {folder} holds {folderContents}, not {wantedName}{likeness}";
    }

    return $"the path is wrong: {folder} holds {folderContents}, no {wantedName}{likeness}";
}

async Task<string[]> NamesInAsync(string folder)
{
    CallToolResult listed = await surl.CallToolAsync("list_files", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = folder,
    });
    return listed.StructuredContent!.Value
        .GetProperty("entries")
        .EnumerateArray()
        .Select(entry => entry.GetProperty("name").GetString()!)
        .ToArray();
}

// The kinds of the exchange events kept for the server, oldest first.
async Task<List<string?>> ExchangeEventKindsAsync()
{
    CallToolResult result = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_started", "exchange_ended" },
    });
    return result.StructuredContent!.Value
        .GetProperty("events")
        .EnumerateArray()
        .Select(foundEvent => foundEvent.GetProperty("kind").GetString())
        .ToList();
}

// One request line the server received, with the status it answered.
record AnsweredRequest(string Path, string Status);
