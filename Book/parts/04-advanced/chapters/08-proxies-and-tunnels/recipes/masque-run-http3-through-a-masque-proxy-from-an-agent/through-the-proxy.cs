// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent fetches over HTTP/3 through a MASQUE proxy with curl-mcp's curl tool and --masque. A
// surl-mcp server serves HTTP/3; masque-proxy.py plays the proxy, on a TCP port of its own.
// Run: dotnet run through-the-proxy.cs -- <case> <port>
//   udp            a CONNECT-UDP template, to surl.test, a name only the proxy knows (the default)
//   ip             a CONNECT-IP template, to 127.0.0.1
//   direct         the same URL as udp, with no --masque
//   refused        a CONNECT-UDP template, to nowhere.test, a name the proxy cannot resolve
//   no-variable    a template that names no variable
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "udp";
string proxyPort = args.Length > 1 ? args[1] : "8443";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

string serverPort = await StartHttp3ServerAsync(surl);
using Process proxy = await StartProxyAsync(proxyPort);
try
{
    List<string> curlArguments = ArgumentsFor(scenario, proxyPort, serverPort);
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
    await PrintTunnelTheProxyOpenedAsync(proxy, serverPort);
    await PrintTransportTheServerSawAsync(surl);
    return ReportToolError(result);
}
finally
{
    // Stop only the proxy this program started, by its own process handle.
    proxy.Kill(entireProcessTree: true);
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

// surl-mcp: HTTPS with the certificate and key from setup, and HTTP/3 beside it on the same port.
// Port 0 lets the system pick; the port it picked is returned.
static async Task<string> StartHttp3ServerAsync(McpClient surl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "https://127.0.0.1:0" },
        ["arguments"] = new[] { "--cert", "server.pem", "--key", "server.key", "--http3" },
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });
    string boundUrl = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
    return new Uri(boundUrl).Port.ToString();
}

// masque-proxy.py writes one "MASQUE proxy on" line once it listens; the fetch waits for that line.
// surl.test is a name only the proxy knows: it resolves it to 127.0.0.1.
static async Task<Process> StartProxyAsync(string proxyPort)
{
    var startInfo = new ProcessStartInfo("python3", ["masque-proxy.py", proxyPort, "--host", "surl.test=127.0.0.1"])
    {
        RedirectStandardOutput = true,
        UseShellExecute = false,
    };
    Process proxy = Process.Start(startInfo)!;
    string? firstLine = await proxy.StandardOutput.ReadLineAsync();
    Console.WriteLine(firstLine ?? "the proxy ended without listening");
    return proxy;
}

// curl-mcp's curl tool takes curl's own --masque; transfer has no field for it.
static List<string> ArgumentsFor(string scenario, string proxyPort, string serverPort)
{
    string proxyAddress = $"http://127.0.0.1:{proxyPort}";
    string? template = scenario switch
    {
        "ip" => $"{proxyAddress}/ip/{{target}}/{{ipproto}}/",
        "no-variable" => $"{proxyAddress}/udp/",
        "direct" => null,
        _ => $"{proxyAddress}/udp/{{target_host}}/{{target_port}}/",
    };
    string serverHost = scenario switch
    {
        "ip" => "127.0.0.1",
        "refused" => "nowhere.test",
        _ => "surl.test",
    };

    List<string> curlArguments = ["--http3-only", "--cacert", "server.pem", "-sS", "-w", "HTTP/%{http_version}\n"];
    if (template is not null)
    {
        curlArguments.AddRange(["--masque", template]);
    }

    curlArguments.Add($"https://{serverHost}:{serverPort}/hello.txt");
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

// The proxy writes one line for each tunnel it opens: the upgrade, the target, and the port or the
// IP protocol number. The server's port changes from run to run, so it is named, not printed.
static async Task PrintTunnelTheProxyOpenedAsync(Process proxy, string serverPort)
{
    Task<string?> nextLine = proxy.StandardOutput.ReadLineAsync();
    Task finished = await Task.WhenAny(nextLine, Task.Delay(TimeSpan.FromSeconds(10)));
    bool didProxyWriteALine = finished == nextLine && nextLine.Result is not null;
    if (!didProxyWriteALine)
    {
        Console.WriteLine("the proxy opened: nothing");
        return;
    }

    string tunnelLine = nextLine.Result!.Replace($" {serverPort}", " <the server's port>");
    Console.WriteLine($"the proxy opened: {tunnelLine}");
}

// surl-mcp's get_exchanges: a QUIC exchange records bytes per stream, with a stream_id; TCP has none.
// The record can trail curl's answer by a moment, so ask again until it is there, for at most 10 s.
static async Task PrintTransportTheServerSawAsync(McpClient surl)
{
    Stopwatch waited = Stopwatch.StartNew();
    bool didServerSeeQuic = false;
    while (!didServerSeeQuic && waited.Elapsed.TotalSeconds < 10)
    {
        didServerSeeQuic = await IsNewestExchangeQuicAsync(surl);
        if (!didServerSeeQuic)
        {
            await Task.Delay(100);
        }
    }

    Console.WriteLine($"the server saw: {(didServerSeeQuic ? "QUIC" : "TCP")}");
}

static async Task<bool> IsNewestExchangeQuicAsync(McpClient surl)
{
    CallToolResult exchanges = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = "s1" });
    JsonElement newestExchange = exchanges.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .LastOrDefault();
    if (newestExchange.ValueKind is not JsonValueKind.Object)
    {
        return false;
    }

    return newestExchange
        .GetProperty("chunks")
        .EnumerateArray()
        .Any(chunk => chunk.TryGetProperty("stream_id", out _));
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
