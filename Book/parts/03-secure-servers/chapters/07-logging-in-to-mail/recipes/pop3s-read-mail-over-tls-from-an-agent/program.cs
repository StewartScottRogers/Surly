// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent reads a test mailbox over pop3s: surl-mcp runs the server, curl-mcp's curl tool is the client,
// and surl-mcp's events show the login the server judged once TLS was up.
// Run: dotnet run program.cs -- <mode>
//   trusted         --cacert names server.pem, the one certificate to trust
//   untrusted       no --cacert, so the certificate signed by its own key is refused
//   wrong-password  trusts server.pem, logs in with a wrong password
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string mode = args[0];

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. It holds
// server.pem, server.key and hi.eml.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// One server: ann's mailbox over pop3s, and smtp in clear on a second port to put mail in it.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "pop3s://127.0.0.1:0", "smtp://127.0.0.1:0" },
    ["arguments"] = new[]
    {
        "--mail-domain", "example.com",
        "--mailbox", "ann@example.com:annpass",
        "--mailbox", "app@example.com:apppass",
        "--cert", "server.pem",
        "--key", "server.key",
    },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string[] boundUrls = startedServer.GetProperty("bound_urls").EnumerateArray().Select(url => url.GetString()!).ToArray();
string pop3sUrl = boundUrls.Single(url => url.StartsWith("pop3s://"));
string smtpUrl = boundUrls.Single(url => url.StartsWith("smtp://"));

JsonElement delivery = await RunCurlAsync(
    "--crlf", "-u", "app@example.com:apppass", "--mail-from", "app@example.com", "--mail-rcpt", "ann@example.com",
    "-T", "hi.eml", smtpUrl + "example.com");
Console.WriteLine($"delivered: exit {ExitCodeOf(delivery)}");

string password = mode == "wrong-password" ? "wrong" : "annpass";
string[] trustServerCertificate = mode == "untrusted" ? [] : ["--cacert", "server.pem"];

if (mode == "untrusted")
{
    JsonElement refused = await RunCurlAsync([.. trustServerCertificate, "-u", $"ann@example.com:{password}", pop3sUrl]);
    Console.WriteLine($"untrusted: exit {ExitCodeOf(refused)}");
}
else if (mode == "wrong-password")
{
    JsonElement refused = await RunCurlAsync([.. trustServerCertificate, "-u", $"ann@example.com:{password}", pop3sUrl]);
    Console.WriteLine($"wrong password: exit {ExitCodeOf(refused)}");
}
else
{
    JsonElement maildrop = await RunCurlAsync([.. trustServerCertificate, "-u", $"ann@example.com:{password}", pop3sUrl]);
    string listing = Regex.Replace(OutputOf(maildrop).Trim(), @"\s+", " ");
    Console.WriteLine($"maildrop: exit {ExitCodeOf(maildrop)}, {listing}");

    JsonElement message = await RunCurlAsync([.. trustServerCertificate, "-u", $"ann@example.com:{password}", pop3sUrl + "1"]);
    string subject = OutputOf(message).Split("\r\n").First(line => line.StartsWith("Subject: "));
    Console.WriteLine($"message 1: exit {ExitCodeOf(message)}, {subject}");
}

await ShowWhatTheServerJudgedAsync();
return 0;

// What the server judged: one login_judged event per decision. The delivery logged in over smtp
// too, so only the pop3s decisions are listed here.
async Task ShowWhatTheServerJudgedAsync()
{
    CallToolResult judged = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
    });
    JsonElement[] decisions = judged.StructuredContent!.Value.GetProperty("events").EnumerateArray()
        .Where(decision => decision.GetProperty("account").GetString() == "ann@example.com")
        .ToArray();
    if (mode == "untrusted")
    {
        Console.WriteLine($"logins judged: {decisions.Length}");
        return;
    }

    JsonElement decision = decisions.First();
    string mechanism = decision.GetProperty("mechanism").GetString()!;
    Console.WriteLine($"login_judged: {mechanism} ann@example.com is_accepted {decision.GetProperty("is_accepted").GetRawText()}");
}

// The curl tool runs curl's own arguments and answers in text that is JSON; -s keeps the progress meter out.
async Task<JsonElement> RunCurlAsync(params string[] curlArguments)
{
    string[] quietArguments = curlArguments.Prepend("-s").ToArray();
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = quietArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}

static int ExitCodeOf(JsonElement answer) => answer.GetProperty("exitCode").GetInt32();

static string OutputOf(JsonElement answer) =>
    answer.GetProperty("standardOutput").GetProperty("content").GetString()!;

static async Task<McpClient> StartHostAsync(string command, string rootVariable, string rootFolder)
{
    var transportOptions = new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = rootFolder },
    };
    return await McpClient.CreateAsync(new StdioClientTransport(transportOptions));
}
