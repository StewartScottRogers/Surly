// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent moves a client from HTTP to HTTPS: surl-mcp serves both during the move and HTTPS
// alone after it; curl-mcp is the client; get_exchanges is the record of what came in.
// Run: dotnet run move-to-https.cs -- <step>
//   moved           during the move: the moved client fetches over https (the default)
//   unmoved         during the move: a client not yet moved fetches over http
//   guard           during the move: a plain URL left in the moved client
//   untrusted       during the move: an https fetch without the test certificate as authority
//   record          during the move: all three calls, then the scheme of every exchange recorded
//   after           after the move: the server again on its https address alone; the moved client
//   after-plain     after the move: a client still on the plain URL
//   after-record    after the move: both clients, then the scheme of every exchange recorded
//   no-certificate  an https listen URL with no certificate
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string step = args.Length > 0 ? args[0] : "moved";
bool isAfterTheMove = step.StartsWith("after");

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

if (step == "no-certificate")
{
    await ReportStartWithoutCertificateAsync();
    return 0;
}

// During the move: the same file over plain HTTP and HTTPS, with the certificate setup: made.
JsonElement server = await StartServerAsync("http://127.0.0.1:0", "https://127.0.0.1:0");
string plainUrl = BoundUrl(server, 0) + "hello.txt";
string secureUrl = BoundUrl(server, 1) + "hello.txt";

if (isAfterTheMove)
{
    server = await RestartOnHttpsAloneAsync();
}

switch (step)
{
    case "moved" or "after":
        await FetchWithMovedClientAsync(secureUrl);
        break;
    case "unmoved" or "after-plain":
        await FetchWithUnmovedClientAsync(plainUrl);
        break;
    case "guard":
        await FetchWithMovedClientAsync(plainUrl);
        break;
    case "untrusted":
        await RunCurlAndReportAsync("client without the CA certificate, https", "-sS", "--proto", "=https", secureUrl);
        break;
    case "record":
        await FetchWithMovedClientAsync(secureUrl);
        await FetchWithUnmovedClientAsync(plainUrl);
        await FetchWithMovedClientAsync(plainUrl);
        await ReportRecordAsync();
        break;
    case "after-record":
        await FetchWithMovedClientAsync(secureUrl);
        await FetchWithUnmovedClientAsync(plainUrl);
        await ReportRecordAsync();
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

// An https listen URL with no certificate: start_server answers why it would not start.
async Task ReportStartWithoutCertificateAsync()
{
    CallToolResult refused = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "https://127.0.0.1:0" },
    });
    JsonElement reason = refused.StructuredContent!.Value;
    bool isToolError = refused.IsError == true;
    Console.WriteLine($"exit_code: {reason.GetProperty("exit_code")} ({reason.GetProperty("exit_code_name")})");
    Console.WriteLine($"tool error: {(isToolError ? "yes" : "no")}");
}

async Task<JsonElement> StartServerAsync(params string[] listenUrls)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = listenUrls,
        ["arguments"] = new[] { "--cert", "server.pem", "--key", "server.key" },
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });
    return started.StructuredContent!.Value;
}

static string BoundUrl(JsonElement startedServer, int index) =>
    startedServer.GetProperty("bound_urls")[index].GetString()!;

static string SchemeOf(string url) => url.Split(':')[0];

// After the move: stop the server and start it again on its HTTPS address alone.
async Task<JsonElement> RestartOnHttpsAloneAsync()
{
    CallToolResult stopped = await surl.CallToolAsync("stop_server", new Dictionary<string, object?>
    {
        ["server_id"] = server.GetProperty("server_id").GetString(),
    });
    Console.WriteLine($"stopped: {stopped.StructuredContent!.Value.GetProperty("exit_code_name")}");

    JsonElement restarted = await StartServerAsync(BoundUrl(server, 1));
    IEnumerable<string> schemes = restarted
        .GetProperty("bound_urls")
        .EnumerateArray()
        .Select(url => SchemeOf(url.GetString()!));
    Console.WriteLine($"bound_urls: {string.Join(" ", schemes)}");
    return restarted;
}

// The moved client: the curl tool with --proto =https, trusting the test certificate with --cacert.
Task FetchWithMovedClientAsync(string url) =>
    RunCurlAndReportAsync($"moved client, {SchemeOf(url)}", "-sS", "--proto", "=https", "--cacert", "server.pem", url);

// What curl printed: the page when it succeeded, else the first line of its error.
async Task RunCurlAndReportAsync(string clientDescription, params string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement run = JsonDocument.Parse(answerText).RootElement;

    JsonElement exitCode = run.GetProperty("exitCode");
    bool hasSucceeded = exitCode.GetInt32() == 0;
    string shown = hasSucceeded
        ? run.GetProperty("standardOutput").GetProperty("content").GetString()!
        : run.GetProperty("standardError").GetProperty("content").GetString()!.Split('\n')[0];
    Console.WriteLine($"{clientDescription}: exitCode {exitCode}, {shown.TrimEnd()}");
}

// A client not yet moved: transfer, which takes any scheme.
async Task FetchWithUnmovedClientAsync(string url)
{
    CallToolResult result = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = url });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;

    JsonElement failure = answer.GetProperty("failure");
    if (failure.ValueKind == JsonValueKind.Null)
    {
        Console.WriteLine($"unmoved client, http: statusCode {answer.GetProperty("statusCode")}");
        return;
    }

    Console.WriteLine($"unmoved client, http: {failure.GetProperty("kind")} exit {failure.GetProperty("exitCode")}");
}

// The record: the scheme of every exchange, and those that came in over plain http.
async Task ReportRecordAsync()
{
    Console.WriteLine($"exchanges: {await ListRecordedSchemesAsync(onlyScheme: null)}");
    Console.WriteLine($"exchanges over http: {await ListRecordedSchemesAsync(onlyScheme: "http")}");
}

async Task<string> ListRecordedSchemesAsync(string? onlyScheme)
{
    var query = new Dictionary<string, object?> { ["server_id"] = server.GetProperty("server_id").GetString() };
    if (onlyScheme is not null)
    {
        query["scheme"] = onlyScheme;
    }

    CallToolResult result = await surl.CallToolAsync("get_exchanges", query);
    string[] schemes = result.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .Select(exchange => exchange.GetProperty("scheme").GetString()!)
        .ToArray();
    return schemes.Length == 0 ? "none" : string.Join(" ", schemes);
}
