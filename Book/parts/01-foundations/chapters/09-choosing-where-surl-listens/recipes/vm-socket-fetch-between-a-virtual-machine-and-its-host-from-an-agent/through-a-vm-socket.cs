// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent fetches through a Hyper-V socket with curl-mcp's curl tool and --vm-socket. A surl-mcp
// server plays the service in the guest, behind hv-relay.ps1, which listens on the socket.
// Run: dotnet run through-a-vm-socket.cs -- <case> <port>
//   fetch              start the server and the relay, fetch hello.txt through the socket (the default)
//   names-only         fetch http://guest.example:1/hello.txt through the socket, show the Host the server saw
//   nothing-listening  fetch through a service that no relay listens on
//   not-an-address     give --vm-socket a value that is no socket address
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "fetch";
string port = args.Length > 1 ? args[1] : "8080";

// The service GUID is the port in the vsock template: <port in hex>-facb-11e6-bd58-64006a7986d3.
string serviceGuid = $"{int.Parse(port):x8}-facb-11e6-bd58-64006a7986d3";
string socketAddress = scenario == "not-an-address" ? "guest" : $"loopback:{serviceGuid}";
string fileUrl = scenario == "names-only" ? "http://guest.example:1/hello.txt" : "http://localhost/hello.txt";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

await StartServerAsync(surl, $"http://127.0.0.1:{port}/");

bool needsRelay = scenario is "fetch" or "names-only";
using Process? relay = needsRelay ? await StartRelayAsync(serviceGuid, port) : null;
try
{
    CallToolResult result = await FetchThroughVmSocketAsync(curl, socketAddress, fileUrl);
    JsonElement answer = ReadJsonAnswer(result);
    JsonElement failure = answer.GetProperty("failure");
    bool hasFailed = failure.ValueKind is not JsonValueKind.Null;
    if (hasFailed)
    {
        string standardError = answer.GetProperty("standardError").GetProperty("content").GetString()!;
        Console.WriteLine($"failure: {failure.GetProperty("kind")} {failure.GetProperty("exitCode")}");
        Console.WriteLine(standardError.Trim());
        return ReportToolError(result);
    }

    string standardOutput = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    Console.Write(standardOutput.Replace("\r\n", "\n"));
    await PrintHostTheServerSawAsync(surl);
    await StopServerAsync(surl);
    return ReportToolError(result);
}
finally
{
    // Stop only the relay this program started, by its own process handle.
    relay?.Kill(entireProcessTree: true);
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

// The service in the guest: a surl-mcp server on a local TCP port, serving one file.
static async Task StartServerAsync(McpClient surl, string listenUrl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { listenUrl },
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from the guest\n" },
    });
    Console.WriteLine(started.StructuredContent!.Value.GetProperty("log_lines")[0].GetString());
}

// hv-relay.ps1 listens on the Hyper-V socket and carries each connection to the server's port.
// It writes one "Relaying" line once it listens; the fetch waits for that line.
static async Task<Process> StartRelayAsync(string serviceGuid, string port)
{
    var startInfo = new ProcessStartInfo("pwsh", ["-NoProfile", "-File", "hv-relay.ps1", serviceGuid, port])
    {
        RedirectStandardOutput = true,
        UseShellExecute = false,
    };
    Process relay = Process.Start(startInfo)!;
    string? firstLine = await relay.StandardOutput.ReadLineAsync();
    Console.WriteLine(firstLine ?? "the relay ended without listening");
    return relay;
}

// curl-mcp's curl tool takes curl's own --vm-socket: every connection opens that socket instead of TCP.
static async Task<CallToolResult> FetchThroughVmSocketAsync(McpClient curl, string socketAddress, string fileUrl)
{
    return await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-sS", "--vm-socket", socketAddress, "-w", "%{http_code}\n", fileUrl },
    });
}

// The URL's host and port are not where curl connected; they are only the Host header the server got.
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

static async Task StopServerAsync(McpClient surl)
{
    CallToolResult stopped = await surl.CallToolAsync("stop_server", new Dictionary<string, object?> { ["server_id"] = "s1" });
    Console.WriteLine($"stopped: {stopped.StructuredContent!.Value.GetProperty("exit_code_name")}");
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
