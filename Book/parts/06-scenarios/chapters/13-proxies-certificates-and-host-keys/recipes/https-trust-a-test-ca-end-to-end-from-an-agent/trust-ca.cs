// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs HTTPS and SMTPS servers whose certificates one test certificate authority signed,
// with surl-mcp, and reaches them with curl-mcp's curl tool trusting that authority alone. The
// certificates come from setup: in recipe.yml.
// Run: dotnet run trust-ca.cs [-- <case>]
//   (no argument)  trust ca.pem: fetch over HTTPS, send over SMTPS, find the mail in Ann's mailbox
//   no-ca          trust nothing: both calls fail
//   stray          trust ca.pem, against a server another authority signed for
//   insecure       skip the check (-k) against that server
//   revocation     trust ca.pem, without --ssl-no-revoke
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string mode = args.Length > 0 ? args[0] : "trusted";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

string httpsUrl = await StartWebServerAsync();
(string mailServerId, string smtpsUrl) = await StartMailServerAsync();

string[] trustArguments = TrustArgumentsFor(mode);

CurlOutcome fetched = await CurlAsync([.. trustArguments, "-s", httpsUrl + "hello.txt"]);
string fetchedText = fetched.ExitCode == 0 ? ", " + fetched.Output.TrimEnd() : "";
Console.WriteLine($"HTTPS: curl exit {fetched.ExitCode}{fetchedText}");

bool isWebOnlyCase = mode is "stray" or "insecure" or "revocation";
if (isWebOnlyCase)
{
    return 0;
}

CurlOutcome sent = await CurlAsync(
[
    .. trustArguments,
    "-s",
    "-u", "app@example.com:apppass",
    "--mail-from", "app@example.com",
    "--mail-rcpt", "ann@example.com",
    "-T", "note.eml",
    "-w", "%{response_code}",
    smtpsUrl + "client.example.com",
]);
string sentReply = sent.ExitCode == 0 ? ", reply " + sent.Output : "";
Console.WriteLine($"SMTPS: curl exit {sent.ExitCode}{sentReply}");
if (sent.ExitCode != 0)
{
    return 0;
}

int messagesInAnnInbox = await CountAnnMessagesOnceDeliveredAsync();
Console.WriteLine($"ann@example.com holds {messagesInAnnInbox}");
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

// HTTPS with the www certificate, or with the one another authority signed.
async Task<string> StartWebServerAsync()
{
    bool isAgainstStrayServer = mode is "stray" or "insecure";
    string certificateName = isAgainstStrayServer ? "stray" : "www";
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "https://127.0.0.1:0" },
        ["arguments"] = new[] { "--cert", $"{certificateName}.pem", "--key", $"{certificateName}.key" },
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });
    return started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
}

// SMTPS with the mail certificate, for example.com: the app's mailbox and Ann's.
async Task<(string ServerId, string Url)> StartMailServerAsync()
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "smtps://127.0.0.1:0" },
        ["arguments"] = new[]
        {
            "--cert", "mail.pem",
            "--key", "mail.key",
            "--mail-domain", "example.com",
            "--mailbox", "app@example.com:apppass",
            "--mailbox", "ann@example.com:annpass",
        },
    });
    JsonElement startedServer = started.StructuredContent!.Value;
    string serverId = startedServer.GetProperty("server_id").GetString()!;
    string url = startedServer.GetProperty("bound_urls")[0].GetString()!;
    return (serverId, url);
}

// The trust every call carries: the test CA alone, and, for Windows, no revocation question.
string[] TrustArgumentsFor(string trustMode)
{
    bool shouldTrustTestCa = trustMode is not ("no-ca" or "insecure");
    bool shouldSkipRevocationCheck = trustMode != "revocation";
    bool shouldSkipVerification = trustMode == "insecure";

    var arguments = new List<string>();
    if (shouldTrustTestCa)
    {
        arguments.AddRange(["--cacert", "ca.pem"]);
    }

    if (shouldSkipRevocationCheck)
    {
        arguments.Add("--ssl-no-revoke");
    }

    if (shouldSkipVerification)
    {
        arguments.Add("-k");
    }

    return arguments.ToArray();
}

// Delivery is asynchronous: wait, with a bound, for the mail to reach Ann's mailbox, then count it.
async Task<int> CountAnnMessagesOnceDeliveredAsync()
{
    await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = mailServerId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "mail",
        ["name"] = "ann@example.com",
        ["timeout_ms"] = 10_000,
    });
    CallToolResult listed = await surl.CallToolAsync("list_messages", new Dictionary<string, object?>
    {
        ["server_id"] = mailServerId,
        ["owner"] = "ann@example.com",
        ["mailbox"] = "INBOX",
    });
    return listed.StructuredContent!.Value.GetProperty("messages").GetArrayLength();
}

// The curl tool runs curl's own arguments and answers exitCode and standardOutput as JSON; a
// nonzero exit is a tool error with the same answer.
async Task<CurlOutcome> CurlAsync(string[] arguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = arguments });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    int exitCode = answer.RootElement.GetProperty("exitCode").GetInt32();
    JsonElement standardOutput = answer.RootElement.GetProperty("standardOutput");
    bool hasOutput = standardOutput.ValueKind == JsonValueKind.Object;
    string output = hasOutput ? standardOutput.GetProperty("content").GetString() ?? "" : "";
    return new CurlOutcome(exitCode, output);
}

record CurlOutcome(int ExitCode, string Output);
