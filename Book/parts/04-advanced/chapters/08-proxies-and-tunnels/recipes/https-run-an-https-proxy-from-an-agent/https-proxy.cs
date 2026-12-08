// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs an https proxy with its own certificate and an https origin with another through
// surl-mcp, and fetches through the proxy with curl-mcp, trusting each peer separately.
// Run: dotnet run https-proxy.cs -- <case>
//   fetch             transfer of an http:// origin through the https proxy, trusting the proxy (the default)
//   untrusted         the same, trusting nothing
//   origin-trust      the same, with the proxy's certificate as caFile, the origin's authority
//   seen              what the proxy received, from get_exchanges
//   both              transfer of an https:// origin, proxyCaFile and caFile each with its own certificate
//   swapped           the same, with the two certificates swapped
//   origin-unchecked  transfer with insecure true, the proxy trusted by nobody
//   proxy-unchecked   the curl tool with --proxy-insecure, the origin trusted
//   no-certificate    start_server with an https proxy and no certificate
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "fetch";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");
var helloFile = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" };

if (scenario == "no-certificate")
{
    await StartProxyWithoutCertificateAsync();
    return 0;
}

// The proxy's server: an https proxy listener with the proxy's certificate, and a plain http origin.
CallToolResult proxyStarted = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["arguments"] = new[] { "--proxy", "https://127.0.0.1:0", "--cert", "proxy.pem", "--key", "proxy.key" },
    ["files"] = helloFile,
});
JsonElement proxyServer = proxyStarted.StructuredContent!.Value;
string plainOriginUrl = proxyServer.GetProperty("bound_urls")[0].GetString()!;
string proxyUrl = proxyServer.GetProperty("bound_urls")[1].GetString()!;

// The https origin, with a certificate of its own.
CallToolResult originStarted = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "https://127.0.0.1:0" },
    ["arguments"] = new[] { "--cert", "origin.pem", "--key", "origin.key" },
    ["files"] = helloFile,
});
string secureOriginUrl = originStarted.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;

if (scenario == "proxy-unchecked")
{
    await FetchWithProxyCheckSkippedAsync();
    return 0;
}

CallToolResult fetched = await curl.CallToolAsync("transfer", TransferFields());
Console.WriteLine(DescribeTransfer(fetched));

if (scenario == "seen")
{
    await ShowWhatTheProxyReceivedAsync();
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

async Task StartProxyWithoutCertificateAsync()
{
    CallToolResult refused = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["arguments"] = new[] { "--proxy", "https://127.0.0.1:0" },
    });
    JsonElement refusal = refused.StructuredContent!.Value;
    string toolError = refused.IsError == true ? "yes" : "no";
    Console.WriteLine($"tool error: {toolError}, exit_code {refusal.GetProperty("exit_code")} {refusal.GetProperty("exit_code_name")}: {refusal.GetProperty("lines")[0]}");
}

// transfer has no field for --proxy-insecure: the curl tool takes curl's own words.
async Task FetchWithProxyCheckSkippedAsync()
{
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-sS", "--max-time", "20", "--proxy-insecure", "--cacert", "origin.pem", "-x", proxyUrl, secureOriginUrl + "hello.txt" },
    });
    JsonElement run = ParseTextAnswer(ran);
    string standardOutput = run.GetProperty("standardOutput").GetProperty("content").GetString()!;
    Console.WriteLine($"curl tool: exitCode {run.GetProperty("exitCode")}, {standardOutput.TrimEnd()}");
}

// curl-mcp transfer: proxyCaFile checks the proxy (--proxy-cacert), caFile the origin (--cacert),
// insecure skips the origin's check only (-k).
Dictionary<string, object?> TransferFields()
{
    bool isSecureOrigin = scenario is "both" or "swapped" or "origin-unchecked";
    string originUrl = isSecureOrigin ? secureOriginUrl : plainOriginUrl;
    var fields = new Dictionary<string, object?>
    {
        ["proxy"] = proxyUrl,
        ["timeoutSeconds"] = 20,
        ["url"] = originUrl + "hello.txt",
    };
    switch (scenario)
    {
        case "fetch" or "seen":
            fields["proxyCaFile"] = "proxy.pem";
            break;
        case "origin-trust":
            fields["caFile"] = "proxy.pem";
            break;
        case "both":
            fields["proxyCaFile"] = "proxy.pem";
            fields["caFile"] = "origin.pem";
            break;
        case "swapped":
            fields["proxyCaFile"] = "origin.pem";
            fields["caFile"] = "proxy.pem";
            break;
        case "origin-unchecked":
            fields["insecure"] = true;
            break;
    }

    return fields;
}

string DescribeTransfer(CallToolResult transferResult)
{
    JsonElement answer = ParseTextAnswer(transferResult);
    JsonElement failure = answer.GetProperty("failure");
    bool hasFailed = failure.ValueKind != JsonValueKind.Null;
    if (hasFailed)
    {
        string toolError = transferResult.IsError == true ? "yes" : "no";
        return $"transfer: exitCode {failure.GetProperty("exitCode")}, tool error: {toolError}";
    }

    string body = answer.GetProperty("body").GetProperty("content").GetString()!.TrimEnd();
    return $"transfer: statusCode {answer.GetProperty("statusCode")}, {body}";
}

// surl-mcp get_exchanges on the proxy's listen URL: the request it decrypted, as text.
async Task ShowWhatTheProxyReceivedAsync()
{
    CallToolResult exchanges = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = proxyServer.GetProperty("server_id").GetString(),
        ["listen_url"] = proxyUrl,
    });
    JsonElement firstReceivedText = exchanges.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .SelectMany(exchange => exchange.GetProperty("chunks").EnumerateArray())
        .First(IsReceivedText);
    string requestLine = firstReceivedText.GetProperty("data").GetString()!.Split("\r\n")[0];
    Console.WriteLine($"the proxy received: {requestLine}");
}

static bool IsReceivedText(JsonElement chunk)
{
    bool isReceived = chunk.GetProperty("direction").GetString() == "received";
    bool isText = chunk.GetProperty("encoding").GetString() == "text";
    return isReceived && isText;
}

// curl-mcp answers in text, as JSON.
static JsonElement ParseTextAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
