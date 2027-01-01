// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs a MASQUE proxy and an HTTP/3 server with surl-mcp, fetches through the proxy with
// curl-mcp's curl tool, and reads what the proxy carried from its events.
// Run: dotnet run masque-proxy.cs -- <scenario>
//   fetch             fetch over HTTP/3 through the proxy and read the tunnel's event (the default)
//   outside-loopback  a target outside loopback
//   login             fetch through a proxy with an account: with no login, a wrong one and the right one
//   no-certificate    a masque listen URL with no certificate
//   tcp               a fetch without --http3-only
//   range             ask for --proxy-allow-origin with a range outside loopback
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "fetch";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

if (scenario == "no-certificate")
{
    CallToolResult refused = await CallStartServerAsync("masque://127.0.0.1:0", []);
    JsonElement refusal = refused.StructuredContent!.Value;
    Console.WriteLine($"start_server refused: {refusal.GetProperty("exit_code")} {refusal.GetProperty("exit_code_name")}");
    return 1;
}

if (scenario == "range")
{
    CallToolResult refused = await CallStartServerAsync("masque://127.0.0.1:0", ["--self-signed", "--proxy-allow-origin", "192.0.2.0/24"]);
    Console.WriteLine(refused.Content.OfType<TextContentBlock>().Single().Text);
    return 1;
}

RunningServer web = await StartServerAsync("https://127.0.0.1:0", ["--self-signed", "--http3"]);
string[] proxyArguments = scenario == "login"
    ? ["--self-signed", "--proxy-user", "alice:s3cret"]
    : ["--self-signed"];
RunningServer proxy = await StartServerAsync("masque://127.0.0.1:0", proxyArguments);

switch (scenario)
{
    case "outside-loopback":
        await FetchThroughProxyAsync("https://192.0.2.1/hello.txt");
        await PrintNewestTunnelAsync("refused");
        break;
    case "tcp":
        await FetchThroughProxyAsync($"https://127.0.0.1:{web.Port}/hello.txt", http3Only: false);
        break;
    case "login":
        await FetchThroughProxyAsync($"https://127.0.0.1:{web.Port}/hello.txt");
        await FetchThroughProxyAsync($"https://127.0.0.1:{web.Port}/hello.txt", "alice:wrong@");
        await FetchThroughProxyAsync($"https://127.0.0.1:{web.Port}/hello.txt", "alice:s3cret@");
        break;
    default:
        await FetchThroughProxyAsync($"https://127.0.0.1:{web.Port}/hello.txt");
        await PrintNewestTunnelAsync("closed");
        break;
}

return 0;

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

async Task<CallToolResult> CallStartServerAsync(string listenUrl, string[] surlArguments)
{
    return await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { listenUrl },
        ["arguments"] = surlArguments,
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });
}

async Task<RunningServer> StartServerAsync(string listenUrl, string[] surlArguments)
{
    CallToolResult started = await CallStartServerAsync(listenUrl, surlArguments);
    JsonElement server = started.StructuredContent!.Value;
    var boundUrl = new Uri(server.GetProperty("bound_urls")[0].GetString()!);
    return new RunningServer(server.GetProperty("server_id").GetString()!, boundUrl.Port);
}

// The login, when there is one, stands before the proxy's address: "alice:s3cret@".
async Task FetchThroughProxyAsync(string url, string login = "", bool http3Only = true)
{
    string template = $"https://{login}127.0.0.1:{proxy.Port}/.well-known/masque/udp/{{target_host}}/{{target_port}}/";
    string[] version = http3Only ? ["--http3-only"] : [];
    await RunCurlAsync(["-sS", "-k", "--max-time", "20", .. version, "--masque", template, url]);
}

async Task RunCurlAsync(string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    Console.Write(answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString());

    JsonElement failure = answer.RootElement.GetProperty("failure");
    if (failure.ValueKind is not JsonValueKind.Null)
    {
        string message = answer.RootElement.GetProperty("standardError").GetProperty("content").GetString()!;
        Console.WriteLine($"curl exit {failure.GetProperty("exitCode")} {message.Trim()}".TrimEnd());
    }
}

// The event for a closed tunnel can trail the fetch by a moment, so ask again for up to 10 s.
async Task PrintNewestTunnelAsync(string state)
{
    var waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        CallToolResult kept = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
        {
            ["server_id"] = proxy.Id,
            ["kinds"] = new[] { "masque_tunnel" },
        });
        JsonElement tunnel = kept.StructuredContent!.Value
            .GetProperty("events")
            .EnumerateArray()
            .LastOrDefault(tunnelEvent => tunnelEvent.GetProperty("state").GetString() == state);
        bool hasTunnel = tunnel.ValueKind is JsonValueKind.Object;
        if (hasTunnel)
        {
            string target = tunnel.GetProperty("target").GetString()!;
            string where = state == "closed" ? $"to our server: {target == $"127.0.0.1:{web.Port}"}" : $"target {target}";
            bool hasCarriedDatagrams = tunnel.GetProperty("datagrams_from_client").GetInt64() > 0;
            Console.WriteLine($"{tunnel.GetProperty("tunnel_kind")} tunnel {state}, {where}, carried datagrams: {hasCarriedDatagrams}");
            return;
        }

        await Task.Delay(100);
    }

    Console.WriteLine($"no tunnel was {state} within 10 s");
}

record RunningServer(string Id, int Port);
