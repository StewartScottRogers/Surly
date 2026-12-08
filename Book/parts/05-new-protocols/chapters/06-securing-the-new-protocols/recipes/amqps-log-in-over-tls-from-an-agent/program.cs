// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent logs in to AMQP over TLS and plain AMQP: surl-mcp starts the broker, curl-mcp logs in, over the official
// MCP SDK. Run: dotnet run program.cs -- <case>
//   login                     alice publishes and reads a message over AMQPS, trusting the certificate
//   plain-refused             the same login over plain AMQP on the same server
//   plaintext-allowed         plain AMQP on a server started with --allow-plaintext-auth
//   wrong-password            a wrong password over AMQPS
//   unknown-user              a user name with no account over AMQPS
//   no-login                  no login at all over AMQPS
//   plaintext-wrong-password  a wrong password over plain AMQP with --allow-plaintext-auth
//   untrusted-certificate     AMQPS with no certificate to trust
//   needs-a-certificate       start an amqps listener with no certificate
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "login";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it, and it holds the certificate.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// One server, two listeners: AMQPS with the certificate setup made, and plain AMQP. One account and, unless a case
// asks for it, no loosening. The options are surl's own words, in arguments.
bool startsWithoutCertificate = scenario == "needs-a-certificate";
bool allowsPlaintextLogin = scenario is "plaintext-allowed" or "plaintext-wrong-password";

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
    ["listen_urls"] = new[] { "amqps://127.0.0.1:0", "amqp://127.0.0.1:0" },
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

// %2F is the virtual host /; the queue follows it.
string amqpsQueueUrl = boundUrls[0].GetString()! + "%2F/orders";
string amqpQueueUrl = boundUrls[1].GetString()! + "%2F/orders";
CallToolResult lastCall = started;

switch (scenario)
{
    case "plain-refused" or "plaintext-allowed":
        await PublishAndReadBackAsync(amqpQueueUrl, "alice:s3cret");
        break;
    case "plaintext-wrong-password":
        await PublishAndReadBackAsync(amqpQueueUrl, "alice:wrong");
        break;
    case "wrong-password":
        await PublishAndReadBackAsync(amqpsQueueUrl, "alice:wrong", trustsCertificate: true);
        break;
    case "unknown-user":
        await PublishAndReadBackAsync(amqpsQueueUrl, "bob:s3cret", trustsCertificate: true);
        break;
    case "no-login":
        await PublishAndReadBackAsync(amqpsQueueUrl, null, trustsCertificate: true);
        break;
    case "untrusted-certificate":
        await PublishAndReadBackAsync(amqpsQueueUrl, "alice:s3cret");
        break;
    default:
        await PublishAndReadBackAsync(amqpsQueueUrl, "alice:s3cret", trustsCertificate: true);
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

// Publish paid, then read it back, as curl would with -d and without. A login that is refused stops at the publish.
async Task PublishAndReadBackAsync(string queueUrl, string? login, bool trustsCertificate = false)
{
    List<string> commonArguments = CommonCurlArguments(login, trustsCertificate);

    JsonElement published = await RunCurlAsync([.. commonArguments, "-d", "paid", queueUrl]);
    int publishExitCode = published.GetProperty("exitCode").GetInt32();
    if (publishExitCode != 0)
    {
        ReportRefusedPublish(publishExitCode, published);
        return;
    }

    await WaitForMessageOnQueueAsync();
    JsonElement read = await RunCurlAsync([.. commonArguments, queueUrl]);
    string? message = read.GetProperty("standardOutput").GetProperty("content").GetString();
    Console.WriteLine($"curl exit {read.GetProperty("exitCode")}: read {message}");
}

// --cacert makes curl trust the certificate; -u is the login.
static List<string> CommonCurlArguments(string? login, bool trustsCertificate)
{
    var commonArguments = new List<string> { "-sS", "-m", "10" };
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
static void ReportRefusedPublish(int exitCode, JsonElement published)
{
    string error = published.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
    bool isLoginRefusal = error.Contains("(67)");
    if (isLoginRefusal)
    {
        Console.WriteLine($"curl exit {exitCode}: {error}");
        return;
    }

    Console.WriteLine($"curl exit {exitCode}");
}

// A publish is not answered: wait, with a bound, for the bus to report the message on the queue.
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
