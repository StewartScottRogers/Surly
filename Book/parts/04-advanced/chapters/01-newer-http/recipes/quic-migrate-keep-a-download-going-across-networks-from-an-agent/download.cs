// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent downloads over HTTP/3 with curl-mcp's curl tool and --quic-migrate. surl-mcp runs two
// servers: s1 serves HTTP/3 beside HTTP/2, s2 is the same server without --http3, so no QUIC listener.
// Run: dotnet run download.cs -- <case>
//   migrate              --quic-migrate --http3-only, to s1 (the default)
//   no-migrate           --no-quic-migrate --http3-only, to s1
//   listed               --extended-help, and the quic-migrate line in it
//   tcp                  --quic-migrate with no HTTP/3 option, to s1
//   no-listener          --quic-migrate --http3-only, to s2
//   no-listener-plain    --http3-only, to s2
//   fallback             --quic-migrate --http3, to s2
//   fallback-plain       --http3, to s2
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "migrate";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

string http3ServerPort = await StartServerAsync(surl, isServingHttp3: true);
string tcpOnlyServerPort = await StartServerAsync(surl, isServingHttp3: false);

List<string> curlArguments = ArgumentsFor(scenario, http3ServerPort, tcpOnlyServerPort);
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
if (scenario == "listed")
{
    PrintQuicMigrateLine(standardOutput);
    return ReportToolError(result);
}

Console.Write(standardOutput.Replace("\r\n", "\n"));
bool didAskTheHttp3Server = scenario is "migrate" or "no-migrate" or "tcp";
if (didAskTheHttp3Server)
{
    await PrintTransportTheServerSawAsync(surl);
}

return ReportToolError(result);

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

// surl-mcp: HTTPS with the certificate and key from setup, and with --http3 HTTP/3 beside it on the
// same port. Port 0 lets the system pick; the port it picked is returned.
static async Task<string> StartServerAsync(McpClient surl, bool isServingHttp3)
{
    List<string> surlArguments = ["--cert", "server.pem", "--key", "server.key"];
    if (isServingHttp3)
    {
        surlArguments.Add("--http3");
    }

    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "https://127.0.0.1:0" },
        ["arguments"] = surlArguments,
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });
    string boundUrl = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
    return new Uri(boundUrl).Port.ToString();
}

// curl-mcp's curl tool takes curl's own --quic-migrate; transfer has no field for it.
static List<string> ArgumentsFor(string scenario, string http3ServerPort, string tcpOnlyServerPort)
{
    if (scenario == "listed")
    {
        return ["--extended-help"];
    }

    List<string> optionsForScenario = scenario switch
    {
        "no-migrate" => ["--no-quic-migrate", "--http3-only"],
        "tcp" => ["--quic-migrate"],
        "no-listener" => ["--quic-migrate", "--http3-only"],
        "no-listener-plain" => ["--http3-only"],
        "fallback" => ["--quic-migrate", "--http3"],
        "fallback-plain" => ["--http3"],
        _ => ["--quic-migrate", "--http3-only"],
    };
    bool isForTheHttp3Server = scenario is "migrate" or "no-migrate" or "tcp";
    string serverPort = isForTheHttp3Server ? http3ServerPort : tcpOnlyServerPort;

    List<string> curlArguments = [.. optionsForScenario, "--cacert", "server.pem", "-sS", "-w", "HTTP/%{http_version}\n"];
    curlArguments.Add($"https://127.0.0.1:{serverPort}/hello.txt");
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

static void PrintQuicMigrateLine(string extendedHelp)
{
    string quicMigrateLine = extendedHelp
        .Split('\n')
        .Select(line => line.TrimEnd('\r'))
        .FirstOrDefault(line => line.StartsWith("quic-migrate:"), "no quic-migrate line");
    Console.WriteLine(quicMigrateLine);
}

// surl-mcp's get_exchanges: a QUIC exchange records bytes per stream, with a stream_id; TCP has none.
// The record can trail curl's answer by a moment, so ask again until it is there, for at most 10 s.
static async Task PrintTransportTheServerSawAsync(McpClient surl)
{
    Stopwatch waited = Stopwatch.StartNew();
    string? transport = null;
    while (transport is null && waited.Elapsed.TotalSeconds < 10)
    {
        transport = await ReadNewestExchangeTransportAsync(surl);
        if (transport is null)
        {
            await Task.Delay(100);
        }
    }

    Console.WriteLine($"the server saw: {transport ?? "nothing"}");
}

static async Task<string?> ReadNewestExchangeTransportAsync(McpClient surl)
{
    CallToolResult exchanges = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = "s1" });
    JsonElement newestExchange = exchanges.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .LastOrDefault();
    if (newestExchange.ValueKind is not JsonValueKind.Object)
    {
        return null;
    }

    bool hasStreamIds = newestExchange
        .GetProperty("chunks")
        .EnumerateArray()
        .Any(chunk => chunk.TryGetProperty("stream_id", out _));
    return hasStreamIds ? "QUIC" : "TCP";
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
