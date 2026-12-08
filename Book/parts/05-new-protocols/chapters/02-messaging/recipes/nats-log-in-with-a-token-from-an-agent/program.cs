// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent logs in to surl-mcp's NATS server with a token through the curl tool, and reads what the server recorded of
// each login, over the official MCP SDK. Run: dotnet run program.cs -- <case>
//   solution      a server that takes anonymous clients accepts a token unchecked (the default)
//   clear         a token over nats://, no loosening: refused
//   clear-events  what the server judged of that
//   loose         --allow-plaintext-auth, a wrong token: refused
//   loose-events  what the server judged of that
//   loose-right   --allow-plaintext-auth, the token the server holds: accepted
//   tls-wrong     natss://, a wrong token
//   tls-none      natss://, no token
//   untrusted     natss://, no trusted certificate
//   wrong-scheme  nats:// to a natss server
//   sent-as-token the record shows the token sent as auth_token, with no user and password
//   record        the record get_exchanges keeps holds what the client sent, token included
//   right         natss://, the token the server holds
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string caseName = args.Length > 0 ? args[0] : "solution";
const string Token = "tok123";
const string WrongToken = "wrong";
bool isOverTls = caseName is "tls-wrong" or "tls-none" or "untrusted" or "wrong-scheme" or "sent-as-token" or "record" or "right";
bool isLoosened = caseName is "loose" or "loose-events" or "loose-right";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
string certificateFile = Path.Combine(workingFolder, "server.pem");
string[] trustTheCertificate = ["--cacert", certificateFile, "--ssl-no-revoke"];
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { isOverTls ? "natss://127.0.0.1:0" : "nats://127.0.0.1:0" },
    ["arguments"] = ServerArguments(),
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

await RunCaseAsync();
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

// The server: the token is an account with no name, --user :tok123.
List<string> ServerArguments()
{
    var serverArguments = new List<string>();
    if (caseName == "solution")
    {
        serverArguments.Add("--allow-anonymous");
    }
    else
    {
        serverArguments.AddRange(["--user", ":" + Token]);
    }

    if (isLoosened)
    {
        serverArguments.Add("--allow-plaintext-auth");
    }

    if (isOverTls)
    {
        serverArguments.AddRange(["--cert", certificateFile, "--key", Path.Combine(workingFolder, "server.key")]);
    }

    return serverArguments;
}

async Task RunCaseAsync()
{
    switch (caseName)
    {
        case "clear":
            await PublishAsync(serverUrl, Token);
            break;
        case "clear-events":
            await PublishAsync(serverUrl, Token);
            Console.WriteLine($"logins judged: {await CountJudgedLoginsAsync()}");
            break;
        case "loose":
            await PublishAsync(serverUrl, WrongToken);
            break;
        case "loose-events":
            await PublishAsync(serverUrl, WrongToken);
            Console.WriteLine($"logins judged: {await CountJudgedLoginsAsync()}");
            break;
        case "loose-right":
            await PublishAsync(serverUrl, Token);
            break;
        case "tls-wrong":
            await PublishAsync(serverUrl, WrongToken, trustTheCertificate);
            break;
        case "tls-none":
            await PublishAsync(serverUrl, null, trustTheCertificate);
            break;
        case "untrusted":
            await PublishAsync(serverUrl, Token);
            break;
        case "wrong-scheme":
            await PublishAsync(serverUrl.Replace("natss://", "nats://"), Token, trustTheCertificate);
            break;
        case "sent-as-token":
            await PublishAsync(serverUrl, WrongToken, trustTheCertificate);
            await PrintHowTheTokenWasSentAsync();
            break;
        case "record":
            await PublishAsync(serverUrl, Token, trustTheCertificate);
            bool doesRecordHoldTheToken = (await RecordedTextAsync()).Contains(Token);
            Console.WriteLine($"record holds the token: {doesRecordHoldTheToken}");
            break;
        case "right":
            await PublishAsync(serverUrl, Token, trustTheCertificate);
            break;
        default:
            await PublishAsync(serverUrl, Token);
            break;
    }
}

// The curl tool runs curl's own arguments: -s keeps the progress meter out, -S puts an error message back, and a token is
// -u with the token as the user name and nothing after the colon. A refusal is an exit code and a message, not a tool error;
// a TLS error's wording is the TLS library's, so only its code is shown.
async Task PublishAsync(string targetUrl, string? token, params string[] extraCurlArguments)
{
    var curlArguments = new List<string> { "-s", "-S" };
    curlArguments.AddRange(extraCurlArguments);
    if (token is not null)
    {
        curlArguments.AddRange(["-u", token + ":"]);
    }

    curlArguments.AddRange(["-d", "paid", targetUrl + "orders.new"]);
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments.ToArray() });
    JsonElement answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text).RootElement;
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    string errorText = answer.GetProperty("standardError").GetProperty("content").GetString()?.TrimEnd() ?? "";
    Console.WriteLine(PublishOutcome(exitCode, errorText));
}

string PublishOutcome(int exitCode, string errorText)
{
    return exitCode switch
    {
        0 => "published",
        60 => $"refused: exit {exitCode}",
        _ => $"refused: exit {exitCode}, {errorText}",
    };
}

async Task PrintHowTheTokenWasSentAsync()
{
    string connectLine = Regex.Match(await RecordedTextAsync(), "CONNECT [^\r\n]*").Value;
    string authTokenField = Regex.Match(connectLine, "\"auth_token\":\"[^\"]*\"").Value;
    bool hasUser = connectLine.Contains("\"user\"");
    bool hasPassword = connectLine.Contains("\"pass\"");
    Console.WriteLine($"auth_token: {authTokenField}, user: {hasUser}, pass: {hasPassword}");
}

// The server ends the client's exchange a moment after the client has gone, so the agent waits for that event, with a
// bound and not a sleep, before it reads the server's record.
async Task WaitForExchangeToEndAsync()
{
    await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_ended" },
        ["timeout_ms"] = 10000,
    });
}

// The logins the server judged: login_judged events. A login refused unchecked, because of where it travelled, is not one.
async Task<int> CountJudgedLoginsAsync()
{
    await WaitForExchangeToEndAsync();
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
    });
    return events.StructuredContent!.Value.GetProperty("events").GetArrayLength();
}

// The server's record of every exchange, as text: what the client sent and what the server sent back.
async Task<string> RecordedTextAsync()
{
    await WaitForExchangeToEndAsync();
    CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    IEnumerable<string?> chunkTexts = result.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .SelectMany(exchange => exchange.GetProperty("chunks").EnumerateArray())
        .Select(chunk => chunk.GetProperty("data").GetString());
    return string.Concat(chunkTexts);
}
