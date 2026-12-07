// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A bug report says: "curl --digest -u app:s3cret -X PUT -d @report.csv http://host/reports/today.csv stores the
// report as one line." The agent runs that command through curl-mcp's curl tool against a surl-mcp stand-in, checks
// what the server stored against the file, and keeps the recorded exchange as evidence. As a test it exits 0 when the
// stored copy equals the file, 1 when the report is reproduced, 2 when the stand-in could not show either.
// Run: dotnet run reproduce.cs -- <case>
//   reported      the command as the report gives it (the default)
//   data-binary   the same command with --data-binary in place of -d
//   no-uploads    the reported command against a stand-in started without --allow-uploads
#:package ModelContextProtocol.Core@2.4.0

using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string caseName = args.Length > 0 ? args[0] : "reported";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. The report's file is here.
string here = Directory.GetCurrentDirectory();
File.WriteAllText("report.csv", "id,total\n1,42\n2,7\n");
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", here);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", here);

// The stand-in for the reporter's server: the account the command logs in with, and uploads allowed.
bool shouldAllowUploads = caseName != "no-uploads";
string[] serverArguments = shouldAllowUploads
    ? ["--user", "app:s3cret", "--allow-uploads"]
    : ["--user", "app:s3cret"];
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["arguments"] = serverArguments,
    ["files"] = new Dictionary<string, string> { ["reports/README.txt"] = "Reports land here.\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string boundUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

// The command from the report, with the stand-in's URL; -s -S -m 10 only keep it quiet and bounded.
string dataOption = caseName == "data-binary" ? "--data-binary" : "-d";
string[] command = ["--digest", "-u", "app:s3cret", "-X", "PUT", dataOption, "@report.csv", boundUrl + "reports/today.csv"];
string[] curlArguments = ["-s", "-S", "-m", "10", "-w", "%{http_code}", .. command];
CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
JsonElement curlAnswer = JsonDocument.Parse(ran.Content.OfType<TextContentBlock>().Single().Text).RootElement;
string curlOutput = curlAnswer.GetProperty("standardOutput").GetProperty("content").GetString()!;
string status = curlOutput[^3..];
string commandWithoutUrl = string.Join(' ', command[..^1]);
Console.WriteLine($"curl {commandWithoutUrl} .../reports/today.csv: exit {curlAnswer.GetProperty("exitCode")}, status {status}");

// Wait, at most 10 s, until surl has ended the exchange, then keep it as evidence, a line per chunk as it crossed.
CallToolResult ended = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
{
    ["server_id"] = serverId,
    ["kinds"] = new[] { "exchange_ended" },
    ["timeout_ms"] = 10000,
});
long exchangeId = ended.StructuredContent!.Value.GetProperty("event").GetProperty("exchange_id").GetInt64();
CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
{
    ["server_id"] = serverId,
    ["after_exchange_id"] = exchangeId - 1,
    ["max_exchanges"] = 1,
});
JsonElement exchange = recorded.StructuredContent!.Value.GetProperty("exchanges")[0];
JsonElement chunks = exchange.GetProperty("chunks");
Directory.CreateDirectory("evidence");
string evidencePath = Path.Combine("evidence", $"{caseName}-exchange-{exchangeId}.txt");
File.WriteAllText(evidencePath, EvidenceText(command, chunks));
Console.WriteLine($"evidence: {evidencePath.Replace('\\', '/')}, {chunks.GetArrayLength()} chunks");

// What the client sent: the last request of the exchange (Digest answers a challenge first), its head and body.
string lastRequest = LastPutRequest(chunks);
int headEnd = lastRequest.IndexOf("\r\n\r\n", StringComparison.Ordinal);
string[] headLines = lastRequest[..headEnd].Split("\r\n");
string requestBody = lastRequest[(headEnd + 4)..];
string contentTypeLine = headLines.First(line => line.StartsWith("Content-Type: "));
Console.WriteLine($"request: {headLines[0]}; {contentTypeLine}; body {Quoted(requestBody)}");

// The test: the stored copy must equal the file.
string expected = File.ReadAllText("report.csv");
CallToolResult read = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
{
    ["server_id"] = serverId,
    ["path"] = "/reports/today.csv",
});
if (read.IsError == true)
{
    string refusal = read.Content.OfType<TextContentBlock>().First().Text.Trim();
    Console.WriteLine($"not reproduced: the stand-in stored nothing ({refusal}); it answered {status}");
    return 2;
}

string stored = read.StructuredContent!.Value.GetProperty("text").GetString()!;
Console.WriteLine($"stored: {Quoted(stored)}, {CountLineFeeds(stored)} line feeds; report.csv has {CountLineFeeds(expected)}");
if (stored == expected)
{
    Console.WriteLine("PASS: the stored copy equals report.csv");
    return 0;
}

bool wasBodyAlreadyTheStoredCopy = requestBody == stored;
string bodyVerdict = wasBodyAlreadyTheStoredCopy
    ? "was already the stored copy, so the client sent it so"
    : "differs from the stored copy";
Console.WriteLine($"REPRODUCED: the stored copy differs from report.csv; the request body {bodyVerdict}");
return 1;

static async Task<McpClient> StartHostAsync(string hostName, string rootVariable, string root)
{
    var transportOptions = new StdioClientTransportOptions
    {
        Name = hostName,
        Command = hostName,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = root },
    };
    return await McpClient.CreateAsync(new StdioClientTransport(transportOptions));
}

static string EvidenceText(string[] command, JsonElement chunks)
{
    var evidence = new StringBuilder($"# {string.Join(' ', command)}\n");
    foreach (JsonElement chunk in chunks.EnumerateArray())
    {
        string at = chunk.GetProperty("at").GetString()!;
        string side = IsFromClient(chunk) ? "client" : "server";
        evidence.Append($"{at} {side}: {Quoted(chunk.GetProperty("data").GetString())}\n");
    }

    return evidence.ToString();
}

static string LastPutRequest(JsonElement chunks)
{
    IEnumerable<string?> clientData = chunks
        .EnumerateArray()
        .Where(IsFromClient)
        .Select(chunk => chunk.GetProperty("data").GetString());
    string sentByClient = string.Concat(clientData);
    return sentByClient[sentByClient.LastIndexOf("PUT ", StringComparison.Ordinal)..];
}

static bool IsFromClient(JsonElement chunk) => chunk.GetProperty("direction").GetString() == "received";

static int CountLineFeeds(string text) => text.Count(character => character == '\n');

// A string as it would be written in C#, so line feeds show.
static string Quoted(string? text)
{
    string escaped = (text ?? "")
        .Replace("\\", "\\\\")
        .Replace("\"", "\\\"")
        .Replace("\r", "\\r")
        .Replace("\n", "\\n");
    return $"\"{escaped}\"";
}
