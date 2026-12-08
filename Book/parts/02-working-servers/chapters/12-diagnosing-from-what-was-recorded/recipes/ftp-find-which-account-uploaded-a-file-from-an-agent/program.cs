// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Two accounts upload export.csv to a surl-mcp FTP server through curl-mcp's curl tool: alice the right file, bob a
// wrong one, then alice one past the size limit. The agent names who stored the file from get_events.
// Run: dotnet run program.cs -- <case>
//   who             who stored /export.csv, and who stored it last
//   uploads         what each upload got back
//   file            what /export.csv holds now
//   refused         the exchanges with a STOR, against the store changes
//   record          the PASS lines in get_exchanges
//   log-file        a start_server that asks for a log file
//   plaintext-off   the same uploads without --allow-plaintext-auth
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args[0];
bool shouldAllowPlaintextLogin = scenario != "plaintext-off";
bool shouldAskForLogFile = scenario == "log-file";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. The uploads are written here.
string workingFolder = Directory.GetCurrentDirectory();
File.WriteAllText("good.csv", "id,total\n1,42\n");
File.WriteAllText("bad.csv", "id,total\n1,0\n");
IEnumerable<string> bigFileRows = Enumerable.Range(1, 20).Select(rowNumber => $"{rowNumber},42\n");
File.WriteAllText("big.csv", string.Concat(bigFileRows));
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl-mcp: two accounts, passwords taken over plain FTP, uploads up to 100 bytes.
var serverArguments = new List<string> { "--user", "alice:north-7", "--user", "bob:south-9", "--allow-uploads", "--max-filesize", "100" };
if (shouldAllowPlaintextLogin)
{
    serverArguments.Add("--allow-plaintext-auth");
}

if (shouldAskForLogFile)
{
    serverArguments.AddRange(["--log-file", "surl.log"]);
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "ftp://127.0.0.1:0" },
    ["arguments"] = serverArguments,
});
if (started.IsError == true)
{
    Console.WriteLine($"start_server: {started.Content.OfType<TextContentBlock>().Single().Text}");
    return 0;
}

JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string exportUrl = startedServer.GetProperty("bound_urls")[0].GetString()! + "export.csv";

// The uploads: each curl tool call is one connection, so one exchange.
string[] uploadResults =
[
    await UploadAsync("alice:north-7", "good.csv"),
    await UploadAsync("bob:south-9", "bad.csv"),
    await UploadAsync("alice:north-7", "big.csv"),
];
await WaitForEveryExchangeToEndAsync();

switch (scenario)
{
    case "who":
        await PrintWhoStoredTheFileAsync();
        break;
    case "uploads":
    case "plaintext-off":
        Array.ForEach(uploadResults, Console.WriteLine);
        break;
    case "file":
        await PrintTheStoredFileAsync();
        break;
    case "refused":
        await PrintUploadsAskedAgainstStoredAsync();
        break;
    case "record":
        await PrintRecordedPassLinesAsync();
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

// The finding: each store change to the path, joined by exchange_id to the login judged on that exchange.
async Task PrintWhoStoredTheFileAsync()
{
    List<JsonElement> loginJudgements = await EventsAsync(new() { ["kinds"] = new[] { "login_judged" } });
    Dictionary<long, string> accountByExchangeId = loginJudgements
        .Where(judgement => judgement.GetProperty("is_accepted").GetBoolean())
        .ToDictionary(
            judgement => judgement.GetProperty("exchange_id").GetInt64(),
            judgement => judgement.GetProperty("account").GetString()!);

    string lastAccount = "";
    foreach (JsonElement change in await StoreChangesToTheExportAsync())
    {
        long exchangeId = change.GetProperty("exchange_id").GetInt64();
        lastAccount = accountByExchangeId[exchangeId];
        Console.WriteLine($"exchange {exchangeId}: {lastAccount} stored {change.GetProperty("name").GetString()}");
    }

    if (lastAccount == "")
    {
        Console.WriteLine("no store change to /export.csv");
        return;
    }

    Console.WriteLine($"last stored by {lastAccount}");
}

async Task PrintTheStoredFileAsync()
{
    CallToolResult read = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/export.csv",
    });
    Console.Write(read.StructuredContent!.Value.GetProperty("text").GetString());
}

async Task PrintUploadsAskedAgainstStoredAsync()
{
    List<string> textsSent = await TextSentInEachExchangeAsync();
    int uploadsAsked = textsSent.Count(text => text.Contains("STOR export.csv\r\n"));
    int uploadsStored = (await StoreChangesToTheExportAsync()).Count;
    Console.WriteLine($"{uploadsAsked} exchanges with STOR export.csv, {uploadsStored} store changes");
}

async Task PrintRecordedPassLinesAsync()
{
    List<string> textsSent = await TextSentInEachExchangeAsync();
    IEnumerable<string> passLines = textsSent
        .SelectMany(text => text.Split("\r\n"))
        .Where(line => line.StartsWith("PASS "));
    foreach (string line in passLines)
    {
        Console.WriteLine(line);
    }
}

Task<List<JsonElement>> StoreChangesToTheExportAsync()
{
    return EventsAsync(new() { ["kinds"] = new[] { "store_changed" }, ["name"] = "/export.csv" });
}

// The record is kept as exchanges run: wait, with a bound, until every exchange that started has ended.
async Task WaitForEveryExchangeToEndAsync()
{
    for (int attempt = 0; attempt < 50; attempt++)
    {
        int startedCount = (await EventsAsync(new() { ["kinds"] = new[] { "exchange_started" } })).Count;
        int endedCount = (await EventsAsync(new() { ["kinds"] = new[] { "exchange_ended" } })).Count;
        if (startedCount == endedCount)
        {
            return;
        }

        await Task.Delay(200);
    }
}

// get_events answers the events kept that match, oldest first.
async Task<List<JsonElement>> EventsAsync(Dictionary<string, object?> filters)
{
    filters["server_id"] = serverId;
    CallToolResult result = await surl.CallToolAsync("get_events", filters);
    return result.StructuredContent!.Value
        .GetProperty("events")
        .EnumerateArray()
        .Select(foundEvent => foundEvent.Clone())
        .ToList();
}

// get_exchanges answers each exchange's chunks; the text the client sent is its received chunks joined.
async Task<List<string>> TextSentInEachExchangeAsync()
{
    CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    return result.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .Select(TextTheClientSent)
        .ToList();
}

string TextTheClientSent(JsonElement exchange)
{
    IEnumerable<string?> receivedText = exchange
        .GetProperty("chunks")
        .EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
        .Where(chunk => chunk.GetProperty("encoding").GetString() == "text")
        .Select(chunk => chunk.GetProperty("data").GetString());
    return string.Concat(receivedText);
}

// The curl tool runs curl's own arguments, one list item each, with no shell. A refusal is an answer with a
// non-zero exitCode, not a failure of the call.
async Task<string> UploadAsync(string login, string fileName)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-sS", "-u", login, "-T", fileName, exportUrl },
    });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    string accountName = login.Split(':')[0];
    string uploadResult = $"{accountName} {fileName}: exit {answer.GetProperty("exitCode")}";
    string errorText = ErrorTextOf(answer);

    if (errorText == "")
    {
        return uploadResult;
    }

    return $"{uploadResult} {errorText}";
}

string ErrorTextOf(JsonElement answer)
{
    JsonElement standardError = answer.GetProperty("standardError");
    if (standardError.ValueKind == JsonValueKind.Null)
    {
        return "";
    }

    return standardError.GetProperty("content").GetString()!.Trim();
}
