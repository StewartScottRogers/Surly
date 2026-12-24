// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts the far end of a WireGuard tunnel with surl-mcp, fetches a file through it with
// curl-mcp, and asks the server whose key it accepted.
// Run: dotnet run serve-a-peer.cs -- <case>
//   fetch          the client whose key the server lists (the default)
//   stranger       a client whose key the server does not list
//   loopback-only  surl-mcp started without --allow-non-loopback
//   outside-root   a key file for the server that lies outside the folder surl-mcp is confined to
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Test keys on purpose: each private key is the base64 of a sentence that says so.
const string ClientPrivateKey = "eW91ciB0ZXN0IGtleSwgbmV2ZXIgZm9yIHJlYWwgMDI=";
const string ClientPublicKey = "XTtX2ao3SrlkIQHRm7zQ/uMH3/fbSgA6F5ZWidiHwzU=";
const string StrangerPrivateKey = "b3RoZXIgdGVzdCBrZXkgbmV2ZXIgZm9yIHJlYWwgMDM=";

string scenario = args.Length > 0 ? args[0] : "fetch";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. surl-mcp counts
// 10.77.0.1 as an address that is not loopback, so whoever starts it has to allow that.
string workingFolder = Directory.GetCurrentDirectory();
string[] surlHostArguments = scenario is "loopback-only" ? [] : ["--allow-non-loopback"];
await using McpClient surl = await StartHostAsync("surl-mcp", surlHostArguments, "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", [], "CURL_MCP_ROOT", workingFolder);

List<string> peerArguments = ["--wireguard-peer", $"{ClientPublicKey},10.77.0.2"];
if (scenario is "outside-root")
{
    peerArguments.AddRange(["--wireguard-private-key", "../surl.key"]);
}

CallToolResult started = await StartPeerAsync(surl, peerArguments);
if (started.IsError == true)
{
    Console.WriteLine($"not started: {started.Content.OfType<TextContentBlock>().First().Text}");
    return 1;
}

JsonElement server = started.StructuredContent!.Value;
string clientPrivateKey = scenario is "stranger" ? StrangerPrivateKey : ClientPrivateKey;
File.WriteAllText("wg0.conf", WireGuardFileFor(server, clientPrivateKey));

CallToolResult fetched = await curl.CallToolAsync("curl", new Dictionary<string, object?>
{
    ["args"] = new[] { "-sS", "--connect-timeout", "10", "--wireguard", "wg0.conf", "http://10.77.0.1/hello.txt" },
});
PrintCurlAnswer(fetched);
await PrintHandshakeAsync(surl, server.GetProperty("server_id").GetString()!);
return fetched.IsError == true ? 1 : 0;

static async Task<McpClient> StartHostAsync(
    string command, string[] hostArguments, string rootVariable, string rootFolder)
{
    var transportOptions = new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        Arguments = hostArguments,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = rootFolder },
    };
    return await McpClient.CreateAsync(new StdioClientTransport(transportOptions));
}

// The tunnel on a free UDP port, and an HTTP server at 10.77.0.1, the server's address inside it.
static async Task<CallToolResult> StartPeerAsync(McpClient surl, List<string> peerArguments)
{
    return await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "wireguard://127.0.0.1:0", "http://10.77.0.1/" },
        ["arguments"] = peerArguments,
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from inside the tunnel\n" },
    });
}

// The client's wg-quick file. The server made its own key at start and wrote its public half to the log.
static string WireGuardFileFor(JsonElement server, string clientPrivateKey)
{
    const string KeyLineStart = "wireguard public key: ";
    string serverPublicKey = server.GetProperty("log_lines")
        .EnumerateArray()
        .Select(line => line.GetString()!)
        .First(line => line.StartsWith(KeyLineStart))
        .Substring(KeyLineStart.Length);
    int tunnelPort = new Uri(server.GetProperty("bound_urls")[0].GetString()!).Port;
    return $"""
        [Interface]
        PrivateKey = {clientPrivateKey}
        Address = 10.77.0.2/32

        [Peer]
        PublicKey = {serverPublicKey}
        Endpoint = 127.0.0.1:{tunnelPort}
        AllowedIPs = 10.77.0.0/24
        """;
}

static void PrintCurlAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    JsonElement failure = answer.GetProperty("failure");
    if (failure.ValueKind is not JsonValueKind.Null)
    {
        Console.WriteLine($"failure: {failure.GetProperty("kind")} {failure.GetProperty("exitCode")}");
        return;
    }

    Console.Write(answer.GetProperty("standardOutput").GetProperty("content").GetString());
}

// The server judged the handshake as a login, with the client's public key as the account.
static async Task PrintHandshakeAsync(McpClient surl, string serverId)
{
    CallToolResult judged = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
        ["timeout_ms"] = 5000,
    });
    JsonElement handshake = judged.StructuredContent!.Value.GetProperty("event");
    string verdict = handshake.GetProperty("is_accepted").GetBoolean() ? "accepted" : "refused";
    Console.WriteLine($"the server {verdict} the key {handshake.GetProperty("account").GetString()}");
}
