// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent finds out why an FTP client's login failed with exit 67: surl-mcp runs the server, curl-mcp's
// curl tool plays the client, and the agent reads the login_judged events and, when there are none, the
// recorded exchange, to tell a wrong password from a password refused because it came in clear.
// server.pem and server.key are in the folder.
// Run: dotnet run diagnose-login.cs -- <case>
//   wrong    the client logs in over TLS with a wrong password
//   clear    the client sends the right password without TLS
//   clear-wrong  a wrong password without TLS
//   right    the right password over TLS
//   allowed  the clear case against a server started with --allow-plaintext-auth
//   record   the clear case, also checking that the record holds the password as sent
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "wrong";
bool shouldAllowPlaintextLogin = scenario == "allowed";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// FTP with a certificate, so a client can ask for TLS, one account, and a report to fetch.
var serverArguments = new List<string> { "--cert", "server.pem", "--key", "server.key", "--user", "app:s3cret" };
if (shouldAllowPlaintextLogin)
{
    serverArguments.Add("--allow-plaintext-auth");
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "ftp://127.0.0.1:0" },
    ["arguments"] = serverArguments.ToArray(),
    ["files"] = new Dictionary<string, string> { ["out/report.csv"] = "region,total\r\nnorth,1200\r\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string ftpUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

await FetchTheReportAsync();
long exchangeId = await WaitForTheExchangeToEndAsync();
List<JsonElement> loginJudgements = await LoginJudgementsOfAsync(exchangeId);
foreach (JsonElement judgement in loginJudgements)
{
    Console.WriteLine($"login_judged: account {judgement.GetProperty("account")}, mechanism {judgement.GetProperty("mechanism")}, is_accepted {judgement.GetProperty("is_accepted")}");
}

List<RecordedLine> recordedLines = await RecordedLinesOfAsync(exchangeId);
List<string> clientCommands = recordedLines
    .Where(line => line.IsFromClient)
    .Select(line => line.Text)
    .ToList();
PrintLoginCommands(clientCommands);
PrintDiagnosis(loginJudgements, clientCommands, recordedLines);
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

// The client's attempt.
async Task FetchTheReportAsync()
{
    string[] loginArguments = scenario switch
    {
        "wrong" => ["--ssl-reqd", "--cacert", "server.pem", "-u", "app:s3cert"],
        "right" => ["--ssl-reqd", "--cacert", "server.pem", "-u", "app:s3cret"],
        "clear-wrong" => ["-u", "app:s3cert"],
        _ => ["-u", "app:s3cret"],
    };
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = (string[])["-sS", .. loginArguments, "-o", "report.csv", ftpUrl + "out/report.csv"],
    });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    int exitCode = answer.RootElement.GetProperty("exitCode").GetInt32();
    string errorText = answer.RootElement.GetProperty("standardError").GetProperty("content").GetString()!.Trim();

    if (errorText.Length == 0)
    {
        Console.WriteLine($"curl exitCode {exitCode}");
        return;
    }

    Console.WriteLine($"curl exitCode {exitCode}, {errorText}");
}

// The record is complete once the server has ended the exchange; wait for that, with a bound.
async Task<long> WaitForTheExchangeToEndAsync()
{
    CallToolResult ended = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_ended" },
        ["scheme"] = "ftp",
        ["timeout_ms"] = 10000,
    });
    return ended.StructuredContent!.Value
        .GetProperty("event")
        .GetProperty("exchange_id")
        .GetInt64();
}

async Task<List<JsonElement>> LoginJudgementsOfAsync(long exchangeId)
{
    CallToolResult judged = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
        ["scheme"] = "ftp",
    });
    return judged.StructuredContent!.Value
        .GetProperty("events")
        .EnumerateArray()
        .Where(judgement => judgement.GetProperty("exchange_id").GetInt64() == exchangeId)
        .ToList();
}

// The exchange itself: what the client sent and what the server answered, a line at a time.
async Task<List<RecordedLine>> RecordedLinesOfAsync(long exchangeId)
{
    CallToolResult got = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["after_exchange_id"] = exchangeId - 1,
        ["max_exchanges"] = 1,
    });
    JsonElement chunks = got.StructuredContent!.Value
        .GetProperty("exchanges")[0]
        .GetProperty("chunks");

    var recordedLines = new List<RecordedLine>();
    foreach (JsonElement chunk in chunks.EnumerateArray())
    {
        bool isFromClient = chunk.GetProperty("direction").GetString() == "received";
        string data = chunk.GetProperty("data").GetString()!;
        string withoutFinalLineEnd = data.EndsWith("\r\n") ? data[..^2] : data;
        IEnumerable<RecordedLine> linesOfChunk = withoutFinalLineEnd
            .Split("\r\n")
            .Select(text => new RecordedLine(isFromClient, text));
        recordedLines.AddRange(linesOfChunk);
    }

    return recordedLines;
}

// The client's commands up to its password; the record keeps PASS as sent, so the agent withholds it.
void PrintLoginCommands(List<string> clientCommands)
{
    int passIndex = clientCommands.FindIndex(command => command.StartsWith("PASS "));
    string passCommand = clientCommands[passIndex];
    int passwordLength = passCommand.Length - "PASS ".Length;
    IEnumerable<string> shownCommands = clientCommands
        .Take(passIndex)
        .Append($"PASS ({passwordLength} characters, withheld)");
    Console.WriteLine("login commands: " + string.Join(", ", shownCommands));

    if (scenario == "record")
    {
        Console.WriteLine($"record holds the password as sent: {passCommand == "PASS s3cret"}");
    }
}

// The agent's reading.
void PrintDiagnosis(List<JsonElement> loginJudgements, List<string> clientCommands, List<RecordedLine> recordedLines)
{
    RecordedLine? lastRefusal = recordedLines.LastOrDefault(line => line is { IsFromClient: false } && line.Text.StartsWith("530"));
    string refusal = lastRefusal?.Text ?? "";
    bool wasLoginAccepted = loginJudgements.Any(judgement => judgement.GetProperty("is_accepted").GetBoolean());
    bool wasLoginJudged = loginJudgements.Count > 0;

    if (wasLoginAccepted)
    {
        Console.WriteLine("diagnosis: the login was accepted");
        return;
    }

    if (wasLoginJudged)
    {
        Console.WriteLine($"diagnosis: wrong password; the server checked it and refused it ({refusal})");
        return;
    }

    bool didClientAskForTls = clientCommands.Any(command => command.StartsWith("AUTH "));
    string whatTheClientDid = didClientAskForTls ? "asked" : "never asked";
    Console.WriteLine($"diagnosis: no login was judged; the client {whatTheClientDid} for TLS and the server refused the password unchecked ({refusal})");
}

// One protocol line of the recorded exchange, from the client or from the server.
record RecordedLine(bool IsFromClient, string Text);
