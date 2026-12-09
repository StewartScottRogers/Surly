// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent sends and receives an AMQP 1.0 message over TLS: surl-mcp starts the broker, curl-mcp talks to it, over the
// official MCP SDK. Run: dotnet run program.cs -- <case>
//   send-and-receive    alice sends hello to orders and receives it over amqp1s, trusting the certificate
//   plain-refused       the same login over plain amqp1 on the same server
//   plaintext-allowed   plain amqp1 on a server started with --allow-plaintext-auth
//   wrong-password      a wrong password over amqp1s
//   no-login            no login at all over amqp1s
//   untrusted-certificate  amqp1s with no certificate to trust
//   nothing-waiting     a receive at an address nothing was sent to
//   needs-a-certificate start an amqp1s listener with no certificate
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "send-and-receive";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it, and it holds the certificate.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// One server, two listeners: amqp1s with the certificate setup made, and plain amqp1. One account and, unless a case
// asks for it, no loosening. The options are surl's own words, in arguments.
bool startsWithoutCertificate = scenario == "needs-a-certificate";
bool allowsPlaintextLogin = scenario == "plaintext-allowed";

var serverArguments = new List<string> { "--user", "alice:s3cret" };
if (!startsWithoutCertificate)
{
    serverArguments.AddRange(["--cert", "server.pem", "--key", "server.key"]);
}

if (allowsPlaintextLogin)
{
    serverArguments.Add("--allow-plaintext-auth");
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "amqp1s://127.0.0.1:0", "amqp1://127.0.0.1:0" },
    ["arguments"] = serverArguments.ToArray(),
});
if (started.IsError == true)
{
    // A listener of that scheme with no certificate does not start: surl's own exit code, in structured content.
    JsonElement refusal = started.StructuredContent!.Value;
    Console.WriteLine($"exit_code: {refusal.GetProperty("exit_code")} ({refusal.GetProperty("exit_code_name")})");
    Console.WriteLine("tool error: yes");
    return 1;
}

JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
JsonElement boundUrls = startedServer.GetProperty("bound_urls");

// AMQP 1.0 has no virtual host: the address is the path.
string amqp1sUrl = boundUrls[0].GetString()! + "orders";
string amqp1Url = boundUrls[1].GetString()! + "orders";
CallToolResult lastCall = started;

switch (scenario)
{
    case "plain-refused" or "plaintext-allowed":
        await SendAndReceiveAsync(amqp1Url, "alice:s3cret");
        break;
    case "wrong-password":
        await SendAndReceiveAsync(amqp1sUrl, "alice:wrong", trustsCertificate: true);
        break;
    case "no-login":
        await SendAndReceiveAsync(amqp1sUrl, null, trustsCertificate: true);
        break;
    case "untrusted-certificate":
        await SendAndReceiveAsync(amqp1sUrl, "alice:s3cret");
        break;
    case "nothing-waiting":
        await ReceiveAsync(boundUrls[0].GetString()! + "refunds", "alice:s3cret", trustsCertificate: true, seconds: 2);
        break;
    default:
        await SendAndReceiveAsync(amqp1sUrl, "alice:s3cret", trustsCertificate: true);
        break;
}

// The exit code says whether the last call was a tool error: curl's non-zero exit is one.
bool wasLastCallToolError = lastCall.IsError == true;
string toolErrorShown = wasLastCallToolError ? "yes" : "no";
Console.WriteLine($"tool error: {toolErrorShown}");
return wasLastCallToolError ? 1 : 0;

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

// Send hello, then receive it, as curl would with -d and without. A login that is refused stops at the send.
async Task SendAndReceiveAsync(string addressUrl, string? login, bool trustsCertificate = false)
{
    List<string> commonArguments = CommonCurlArguments(login, trustsCertificate, seconds: 10);

    JsonElement sent = await RunCurlAsync([.. commonArguments, "-d", "hello", addressUrl]);
    int sendExitCode = sent.GetProperty("exitCode").GetInt32();
    if (sendExitCode != 0)
    {
        ReportRefusedSend(sendExitCode, sent);
        return;
    }

    await WaitForMessageOnQueueAsync();
    await ReceiveAsync(addressUrl, login, trustsCertificate, seconds: 10);
}

async Task ReceiveAsync(string addressUrl, string? login, bool trustsCertificate, int seconds)
{
    List<string> commonArguments = CommonCurlArguments(login, trustsCertificate, seconds);
    JsonElement received = await RunCurlAsync([.. commonArguments, addressUrl]);
    string? message = received.GetProperty("standardOutput").GetProperty("content").GetString();
    Console.WriteLine($"curl exit {received.GetProperty("exitCode")}: received [{message}]");
}

// --cacert makes curl trust the certificate; -u is the login; -m bounds the call.
static List<string> CommonCurlArguments(string? login, bool trustsCertificate, int seconds)
{
    var commonArguments = new List<string> { "-sS", "-m", seconds.ToString() };
    if (trustsCertificate)
    {
        commonArguments.AddRange(["--cacert", "server.pem"]);
    }

    if (login is not null)
    {
        commonArguments.AddRange(["-u", login]);
    }

    return commonArguments;
}

// Only a login refusal, curl's 67, carries surl's words; a certificate refusal is the TLS library's, so the code alone.
static void ReportRefusedSend(int exitCode, JsonElement sent)
{
    string error = sent.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
    bool isLoginRefusal = error.Contains("(67)");
    Console.WriteLine(isLoginRefusal ? $"curl exit {exitCode}: {error}" : $"curl exit {exitCode}");
}

// A send is not answered: wait, with a bound, for the bus to report the message on the queue.
async Task WaitForMessageOnQueueAsync()
{
    await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "bus",
        ["name"] = "$queue/orders",
        ["timeout_ms"] = 10000,
    });
}

// The curl tool runs curl's own arguments; the answer is JSON text with exitCode and the two streams.
async Task<JsonElement> RunCurlAsync(string[] curlArguments)
{
    lastCall = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = lastCall.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
