// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs a CI job's tests against surl-mcp with curl-mcp, over the official MCP SDK. When a
// test fails it keeps what the server recorded in ci-logs/ for the job to upload: the events, and
// the exchanges with every byte a client sent left out.
// Run: dotnet run keep-logs.cs [-- <ftps password> | log-file]
//   <ftps password>  the password the FTPS test logs in with (the right one, s3cret, by default)
//   log-file         ask start_server for a log file instead, and print its answer
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string ftpsPassword = args.Length > 0 ? args[0] : "s3cret";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

if (ftpsPassword == "log-file")
{
    await AskForALogFileAsync();
    return 1;
}

// The server: a password account and a Bearer token (the empty user name), over HTTPS and FTPS,
// with the certificate and key setup made in this folder.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "https://127.0.0.1:0", "ftps://127.0.0.1:0" },
    ["arguments"] = new[] { "--cert", "server.pem", "--key", "server.key", "--user", "app:s3cret", "--user", ":tok-7f3a9c" },
    ["files"] = new Dictionary<string, string> { ["report.csv"] = "id,total\n1,40\n" },
});
JsonElement server = started.StructuredContent!.Value;
string serverId = server.GetProperty("server_id").GetString()!;
string httpsUrl = server.GetProperty("bound_urls")[0].GetString()!;
string ftpsUrl = server.GetProperty("bound_urls")[1].GetString()!;

// The tests, through curl-mcp's curl tool: the first failure ends the run.
bool hasRunPassed =
    await TestAsync("https password", "-u", "app:s3cret", httpsUrl + "report.csv")
    && await TestAsync("https token", "--oauth2-bearer", "tok-7f3a9c", httpsUrl + "report.csv")
    && await TestAsync("ftps password", "-u", "app:" + ftpsPassword, ftpsUrl + "report.csv");
if (hasRunPassed)
{
    return 0;
}

await WaitForEveryExchangeToEndAsync();
Directory.CreateDirectory("ci-logs");
await KeepTheEventsAsync();
await KeepTheExchangesWithoutWhatClientsSentAsync();
Console.WriteLine("kept ci-logs/events.json, ci-logs/exchanges.txt");
return 1;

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

async Task AskForALogFileAsync()
{
    CallToolResult refused = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "https://127.0.0.1:0" },
        ["arguments"] = new[] { "--log-file", "surl.log" },
    });
    string message = refused.Content.OfType<TextContentBlock>().Single().Text;
    Console.WriteLine($"tool error: {refused.IsError}: {message}");
}

// The server records the end of the last exchange a moment after its client is done: ask again
// until every exchange it started has ended, for at most 10 s, before keeping the record.
async Task WaitForEveryExchangeToEndAsync()
{
    var waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        int unfinishedExchanges = await CountUnfinishedExchangesAsync();
        if (unfinishedExchanges == 0)
        {
            return;
        }

        await Task.Delay(100);
    }
}

async Task<int> CountUnfinishedExchangesAsync()
{
    CallToolResult recorded = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_started", "exchange_ended" },
        ["max_events"] = 500,
    });
    JsonElement[] events = [.. recorded.StructuredContent!.Value.GetProperty("events").EnumerateArray()];
    int startedCount = events.Count(recordedEvent => recordedEvent.GetProperty("kind").GetString() == "exchange_started");
    int endedCount = events.Length - startedCount;
    return startedCount - endedCount;
}

// The events name each login's method and account, never its secret: keep them whole.
async Task KeepTheEventsAsync()
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?> { ["server_id"] = serverId });
    File.WriteAllText("ci-logs/events.json", events.StructuredContent!.Value.GetRawText());
}

// The exchanges hold every byte both ways: keep what the server sent, and only a count of what it received.
async Task KeepTheExchangesWithoutWhatClientsSentAsync()
{
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    var keptText = new StringBuilder();
    bool isPasswordRecorded = false;
    foreach (JsonElement exchange in recorded.StructuredContent!.Value.GetProperty("exchanges").EnumerateArray())
    {
        keptText.Append($"exchange {exchange.GetProperty("exchange_id")} {exchange.GetProperty("scheme")}\n");
        foreach (JsonElement chunk in exchange.GetProperty("chunks").EnumerateArray())
        {
            keptText.Append(KeptLineFor(chunk));
            isPasswordRecorded |= IsReceivedChunkHoldingThePassword(chunk);
        }
    }

    File.WriteAllText("ci-logs/exchanges.txt", keptText.ToString());
    Console.WriteLine($"recorded exchanges hold the password: {isPasswordRecorded}");
}

string KeptLineFor(JsonElement chunk)
{
    string data = chunk.GetProperty("data").GetString()!;
    if (IsSentByTheServer(chunk))
    {
        return $"> {data.TrimEnd('\r', '\n')}\n";
    }

    return $"< {data.Length} {chunk.GetProperty("encoding")} characters received\n";
}

bool IsReceivedChunkHoldingThePassword(JsonElement chunk)
{
    if (IsSentByTheServer(chunk))
    {
        return false;
    }

    string data = chunk.GetProperty("data").GetString()!;
    return data.Contains("PASS " + ftpsPassword);
}

bool IsSentByTheServer(JsonElement chunk)
{
    return chunk.GetProperty("direction").GetString() == "sent";
}

// One test: curl -sS --cacert server.pem <login> <url>, through the curl tool; prints the exit code.
async Task<bool> TestAsync(string label, string loginOption, string loginValue, string url)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-sS", "-f", "--cacert", "server.pem", loginOption, loginValue, "-o", "report.csv", url },
    });
    JsonElement answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text).RootElement;
    Console.WriteLine($"{label}: exit {answer.GetProperty("exitCode")}");
    return result.IsError is not true;
}
