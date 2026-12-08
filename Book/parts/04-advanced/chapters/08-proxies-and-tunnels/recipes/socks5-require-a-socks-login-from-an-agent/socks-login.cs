// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs an origin and a SOCKS5 server with one account through surl-mcp, logs in through it
// with curl-mcp, and reads back from surl-mcp how the server judged the login.
// Run: dotnet run socks-login.cs -- <server> <login>
//   server  open (started with --allow-plaintext-auth, the default) or strict (as surl starts by default)
//   login   right (the default), none, wrong, unknown (a user with no account),
//           or field (the right login in transfer's proxyUser field, not in the proxy URL)
#:package ModelContextProtocol.Core@2.4.0

using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string serverMode = args.Length > 0 ? args[0] : "open";
string loginKind = args.Length > 1 ? args[1] : "right";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// One server: the origin on localhost and a SOCKS5 server; -U gives every proxy listener an account.
List<string> surlArguments = ["-U", "app:socks-pw"];
if (serverMode == "open")
{
    surlArguments.Add("--allow-plaintext-auth");
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://localhost:0", "socks5h://127.0.0.1:0" },
    ["arguments"] = surlArguments,
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string originUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
string socksUrl = startedServer.GetProperty("bound_urls")[1].GetString()!;
ShowStartWarnings();

await FetchThroughSocksAsync();
await ShowJudgedLoginsAsync();
await ShowRecordedRepliesAsync();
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

void ShowStartWarnings()
{
    IEnumerable<JsonElement> warnings = startedServer
        .GetProperty("log_lines")
        .EnumerateArray()
        .Where(logLine => logLine.GetString()!.Contains("warning"));
    foreach (JsonElement warning in warnings)
    {
        Console.WriteLine($"log_lines: {warning.GetString()}");
    }
}

// curl-mcp transfer: a login in the proxy URL as user:password@, or in the proxyUser field.
async Task FetchThroughSocksAsync()
{
    string proxyUrl = loginKind switch
    {
        "right" => socksUrl.Replace("socks5h://", "socks5h://app:socks-pw@"),
        "wrong" => socksUrl.Replace("socks5h://", "socks5h://app:wrong-pw@"),
        "unknown" => socksUrl.Replace("socks5h://", "socks5h://bob:socks-pw@"),
        _ => socksUrl,
    };
    var transferFields = new Dictionary<string, object?>
    {
        ["url"] = originUrl + "hello.txt",
        ["proxy"] = proxyUrl,
        ["timeoutSeconds"] = 20,
    };
    if (loginKind == "field")
    {
        transferFields["proxyUser"] = "app:socks-pw";
    }

    CallToolResult fetched = await curl.CallToolAsync("transfer", transferFields);
    JsonElement answer = ParseTextAnswer(fetched);
    JsonElement failure = answer.GetProperty("failure");
    bool hasFailed = failure.ValueKind != JsonValueKind.Null;
    if (hasFailed)
    {
        string firstFailureLine = failure.GetProperty("text").GetString()!.Split('\n')[0];
        string toolError = fetched.IsError == true ? "yes" : "no";
        Console.WriteLine($"transfer: exitCode {failure.GetProperty("exitCode")}, {firstFailureLine}, tool error: {toolError}");
        return;
    }

    string body = answer.GetProperty("body").GetProperty("content").GetString()!.TrimEnd();
    Console.WriteLine($"transfer: statusCode {answer.GetProperty("statusCode")}, {body}");
}

// surl-mcp get_events: the login the server judged, if it judged one.
async Task ShowJudgedLoginsAsync()
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
        ["listen_url"] = socksUrl,
    });
    JsonElement judgedLogins = events.StructuredContent!.Value.GetProperty("events");
    if (judgedLogins.GetArrayLength() == 0)
    {
        Console.WriteLine("login_judged: none");
    }

    foreach (JsonElement judgedLogin in judgedLogins.EnumerateArray())
    {
        string isAccepted = judgedLogin.GetProperty("is_accepted").GetBoolean().ToString().ToLowerInvariant();
        Console.WriteLine($"login_judged: account {judgedLogin.GetProperty("account")}, mechanism {judgedLogin.GetProperty("mechanism")}, is_accepted {isAccepted}");
    }
}

// surl-mcp get_exchanges: the SOCKS5 server's replies, in hexadecimal, and whether the password is in
// what the client sent, as the server recorded it.
async Task ShowRecordedRepliesAsync()
{
    CallToolResult exchanges = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["listen_url"] = socksUrl,
    });
    JsonElement recordedExchanges = exchanges.StructuredContent!.Value.GetProperty("exchanges");
    foreach (JsonElement exchange in recordedExchanges.EnumerateArray())
    {
        List<SocksChunk> socksChunks = exchange
            .GetProperty("chunks")
            .EnumerateArray()
            .Where(chunk => chunk.GetProperty("encoding").GetString() == "base64")
            .Select(ToSocksChunk)
            .ToList();

        IEnumerable<string> replies = socksChunks
            .Where(chunk => chunk.IsSent)
            .Select(chunk => Convert.ToHexString(chunk.Bytes));
        Console.WriteLine($"replies: {string.Join(' ', replies)}");

        bool isPasswordInRecord = socksChunks.Any(chunk => !chunk.IsSent && Encoding.ASCII.GetString(chunk.Bytes).Contains("socks-pw"));
        Console.WriteLine($"socks-pw in the record: {(isPasswordInRecord ? "yes" : "no")}");
    }
}

static SocksChunk ToSocksChunk(JsonElement chunk)
{
    bool isSent = chunk.GetProperty("direction").GetString() == "sent";
    byte[] bytes = Convert.FromBase64String(chunk.GetProperty("data").GetString()!);
    return new SocksChunk(isSent, bytes);
}

// curl-mcp answers in text, as JSON.
static JsonElement ParseTextAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

// One binary chunk of the SOCKS exchange: which way it went, and its bytes.
record SocksChunk(bool IsSent, byte[] Bytes);
