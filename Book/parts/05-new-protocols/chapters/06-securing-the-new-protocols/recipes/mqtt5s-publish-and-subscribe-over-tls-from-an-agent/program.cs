// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent publishes and subscribes over MQTT 5 with TLS: surl-mcp starts the broker, curl-mcp talks to it, over the
// official MCP SDK. Run: dotnet run program.cs -- <case>
//   publish-and-subscribe  curl publishes 71 and subscribes to the topic, trusting the certificate (the default)
//   later-subscriber       a subscriber that connects after the publish still receives it
//   untrusted-certificate  a subscribe with no certificate to trust
//   wrong-name             a subscribe to localhost, a name the certificate does not carry
//   plain-client           plain mqtt5 to the TLS port
//   needs-a-certificate    start an mqtt5s listener with no certificate
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "publish-and-subscribe";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it, and it holds the certificate.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// One broker: an mqtt5s listener with the certificate, keeping what is published under devices/ and ending a
// subscription once it has sent what it keeps. The options are surl's own words, in arguments.
bool startsWithoutCertificate = scenario == "needs-a-certificate";
var serverArguments = new List<string>
{
    "--allow-anonymous", "--topic", "devices/#;retain", "--mqtt5-disconnect-after-retained",
};
if (!startsWithoutCertificate)
{
    serverArguments.AddRange(["--cert", "server.pem", "--key", "server.key"]);
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "mqtt5s://127.0.0.1:0" },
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
string brokerUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
string topicUrl = brokerUrl + "devices/boiler/temp";
CallToolResult lastCall = started;
long lastSequence = 0;

switch (scenario)
{
    case "untrusted-certificate":
        await SubscribeAsync(topicUrl, trustsCertificate: false);
        break;
    case "wrong-name":
        await SubscribeAsync(topicUrl.Replace("127.0.0.1", "localhost"), trustsCertificate: true);
        break;
    case "plain-client":
        await SubscribeAsync(topicUrl.Replace("mqtt5s://", "mqtt5://"), trustsCertificate: false);
        break;
    case "later-subscriber":
        await PublishAsync(topicUrl, "71");
        await SubscribeAsync(topicUrl, trustsCertificate: true);
        await SubscribeAsync(topicUrl, trustsCertificate: true);
        break;
    default:
        await PublishAsync(topicUrl, "71");
        await SubscribeAsync(topicUrl, trustsCertificate: true);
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

// -d publishes to the topic in the URL path; --cacert makes curl trust the certificate.
async Task PublishAsync(string url, string payload)
{
    JsonElement answer = await RunCurlAsync(["-sS", "-m", "10", "--cacert", "server.pem", "-d", payload, url]);
    Console.WriteLine($"curl publish exit {answer.GetProperty("exitCode")}");

    // A QoS 0 publish is not acknowledged, so curl can return before the broker has kept it. The broker records the
    // end of each client's connection after what it sent is applied: wait for that, not a sleep.
    await WaitForConnectionToEndAsync();
}

// No -d subscribes to the topic and writes each payload.
async Task SubscribeAsync(string url, bool trustsCertificate)
{
    var curlArguments = new List<string> { "-sS", "-m", "5" };
    if (trustsCertificate)
    {
        curlArguments.AddRange(["--cacert", "server.pem"]);
    }

    curlArguments.Add(url);
    JsonElement answer = await RunCurlAsync(curlArguments.ToArray());
    string exitCode = answer.GetProperty("exitCode").ToString();
    string message = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string messageShown = exitCode == "0" ? $": received [{message}]" : "";
    Console.WriteLine($"curl subscribe exit {exitCode}{messageShown}");
}

async Task WaitForConnectionToEndAsync()
{
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["after_sequence"] = lastSequence,
        ["kinds"] = new[] { "exchange_ended" },
        ["timeout_ms"] = 10_000,
    });
    JsonElement found = waited.StructuredContent!.Value;
    JsonElement ended = found.TryGetProperty("event", out JsonElement endedEvent) ? endedEvent : found;
    if (!ended.TryGetProperty("sequence", out JsonElement sequence))
    {
        throw new TimeoutException("the broker did not end curl's connection in 10 s");
    }

    lastSequence = sequence.GetInt64();
}

// The curl tool runs curl's own arguments; the answer is JSON text with exitCode and the two streams.
async Task<JsonElement> RunCurlAsync(string[] curlArguments)
{
    lastCall = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = lastCall.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
