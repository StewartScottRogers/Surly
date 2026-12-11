// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent fetches from a host on a WireGuard network with curl-mcp's curl tool and --wireguard,
// given only a wg-quick file. A surl-mcp server plays the host, behind wg-peer.py, which plays the
// team's side of the tunnel on a UDP port and hands each connection in it to the server's TCP port.
// Run: dotnet run through-the-tunnel.cs -- <case> <port>
//   fetch            start the server and the peer, fetch hello.txt from 10.8.0.1 (the default)
//   outside-tunnel   fetch from 127.0.0.1, where the server listens, with the tunnel still given
//   no-resolver      fetch from localhost through the tunnel
//   stranger         a peer that does not know this file's key, with --connect-timeout 3
//   outside-root     a wg-quick file outside the folder curl-mcp is confined to
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "fetch";
string port = args.Length > 1 ? args[1] : "51820";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

await StartServerAsync(surl, $"http://127.0.0.1:{port}/");
PointEndpointAtPort("wg0.conf", port);

string? peerFile = scenario switch
{
    "fetch" => "peer.conf",
    "stranger" => "other-peer.conf",
    _ => null,
};
using Process? peer = peerFile is null ? null : await StartPeerAsync(peerFile, port);
try
{
    List<string> curlArguments = ArgumentsFor(scenario, port);
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    JsonElement answer = ReadJsonAnswer(result);
    JsonElement failure = answer.GetProperty("failure");
    bool hasFailed = failure.ValueKind is not JsonValueKind.Null;
    if (hasFailed)
    {
        PrintFailure(answer, failure);
        return ReportToolError(result);
    }

    string standardOutput = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    Console.Write(standardOutput.Replace("\r\n", "\n"));
    await PrintHostTheServerSawAsync(surl);
    return ReportToolError(result);
}
finally
{
    // Stop only the peer this program started, by its own process handle.
    peer?.Kill(entireProcessTree: true);
}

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

// The host on the team network: a surl-mcp server on a local TCP port, serving one file.
static async Task StartServerAsync(McpClient surl, string listenUrl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { listenUrl },
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from the team network\n" },
    });
    Console.WriteLine(started.StructuredContent!.Value.GetProperty("log_lines")[0].GetString());
}

// The peer listens on the UDP port with the same number as the server's TCP port, so two runs never
// share one; the wg-quick file's Endpoint is rewritten to name it.
static void PointEndpointAtPort(string configurationFile, string port)
{
    IEnumerable<string> rewrittenLines = File.ReadAllLines(configurationFile)
        .Select(line => line.StartsWith("Endpoint = ") ? $"Endpoint = 127.0.0.1:{port}" : line);
    File.WriteAllLines(configurationFile, rewrittenLines);
}

// wg-peer.py answers the handshake and relays each TCP connection in the tunnel to the server's port.
// It writes one "WireGuard peer on" line once it listens; the fetch waits for that line.
static async Task<Process> StartPeerAsync(string peerFile, string port)
{
    var startInfo = new ProcessStartInfo("python3", ["wg-peer.py", peerFile, port, port])
    {
        RedirectStandardOutput = true,
        UseShellExecute = false,
    };
    Process peer = Process.Start(startInfo)!;
    string? firstLine = await peer.StandardOutput.ReadLineAsync();
    Console.WriteLine(firstLine ?? "the peer ended without listening");
    return peer;
}

// curl-mcp's curl tool takes curl's own --wireguard; transfer has no field for it.
static List<string> ArgumentsFor(string scenario, string port)
{
    string configurationFile = scenario == "outside-root" ? "../wg0.conf" : "wg0.conf";
    string fileUrl = scenario switch
    {
        "outside-tunnel" => $"http://127.0.0.1:{port}/hello.txt",
        "no-resolver" => $"http://localhost:{port}/hello.txt",
        _ => "http://10.8.0.1/hello.txt",
    };
    List<string> curlArguments = ["-sS", "--wireguard", configurationFile, "-w", "%{http_code}\n"];
    if (scenario == "stranger")
    {
        curlArguments.AddRange(["--connect-timeout", "3"]);
    }

    curlArguments.Add(fileUrl);
    return curlArguments;
}

// A refusal before curl runs has no curl exit code; it carries its own text.
static void PrintFailure(JsonElement answer, JsonElement failure)
{
    string failureKind = failure.GetProperty("kind").GetString()!;
    bool didCurlRun = failureKind == "CurlExit";
    if (!didCurlRun)
    {
        Console.WriteLine($"failure: {failureKind}");
        Console.WriteLine(failure.GetProperty("text").GetString()!.Trim());
        return;
    }

    Console.WriteLine($"failure: {failureKind} {failure.GetProperty("exitCode")}");
    string standardError = answer.GetProperty("standardError").GetProperty("content").GetString()!;
    Console.WriteLine(standardError.Trim());
}

// The server saw the request arrive through the tunnel, with the tunnel address as its Host.
static async Task PrintHostTheServerSawAsync(McpClient surl)
{
    JsonElement recorded = await GetSettledExchangesAsync(surl, EndsWithReply);
    JsonElement exchange = recorded.GetProperty("exchanges")[0];
    string requestHead = exchange.GetProperty("chunks")[0].GetProperty("data").GetString()!;
    string hostHeader = requestHead
        .Split("\r\n")
        .First(line => line.StartsWith("Host:"));
    Console.WriteLine($"the server saw {hostHeader}");
}

// get_exchanges, asked again until the record holds what isReady looks for and two answers 100 ms apart
// agree: the server's record can trail curl by a moment. At most 10 s, then the last answer.
static async Task<JsonElement> GetSettledExchangesAsync(McpClient surl, Func<JsonElement, bool> isReady)
{
    JsonElement previousAnswer = default;
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        var exchangesArguments = new Dictionary<string, object?> { ["server_id"] = "s1", ["after_exchange_id"] = 0 };
        CallToolResult result = await surl.CallToolAsync("get_exchanges", exchangesArguments);
        JsonElement answer = result.StructuredContent!.Value.Clone();

        bool hasPreviousAnswer = previousAnswer.ValueKind is not JsonValueKind.Undefined;
        bool isSettled = hasPreviousAnswer && answer.GetRawText() == previousAnswer.GetRawText();
        if (isReady(answer) && isSettled)
        {
            return answer;
        }

        previousAnswer = answer;
        await Task.Delay(100);
    }

    return previousAnswer;
}

// True once the newest exchange ends with something the server sent, as every finished exchange here does.
static bool EndsWithReply(JsonElement answer)
{
    JsonElement newestExchange = answer.GetProperty("exchanges").EnumerateArray().LastOrDefault();
    if (newestExchange.ValueKind is not JsonValueKind.Object)
    {
        return false;
    }

    JsonElement finalChunk = newestExchange.GetProperty("chunks").EnumerateArray().LastOrDefault();
    if (finalChunk.ValueKind is not JsonValueKind.Object)
    {
        return false;
    }

    return finalChunk.GetProperty("direction").GetString() == "sent";
}

// The exit code says whether the last call was a tool error.
static int ReportToolError(CallToolResult result)
{
    bool isToolError = result.IsError == true;
    Console.WriteLine($"tool error: {(isToolError ? "yes" : "no")}");
    return isToolError ? 1 : 0;
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
