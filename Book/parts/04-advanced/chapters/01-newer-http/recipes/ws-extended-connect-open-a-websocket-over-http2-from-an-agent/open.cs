// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent opens a WebSocket over HTTP/2 by extended CONNECT (RFC 8441) with curl-mcp's curl tool.
// surl-mcp's server, started here without --ws-extended-connect, takes the HTTP/1.1 upgrade only, so the
// program starts ws-h2-front.py, an HTTP/2 front, in front of it and stops it on the way out.
// Run: dotnet run open.cs -- <case> <front port>
//   text       --ws-extended-connect h2 to the front, for hello.txt (the default)
//   sent       the same, then the request the front logged
//   echo       -d sends a message to an echo server behind the front
//   plain      no option, straight to surl-mcp's server
//   direct     --ws-extended-connect h2, straight to surl-mcp's server
//   bare       a front that does not advertise SETTINGS_ENABLE_CONNECT_PROTOCOL
//   missing    a path the server does not have
//   h3         --ws-extended-connect h3 with a ws:// URL
//   h1         --ws-extended-connect h1
//   listed     --extended-help, and the ws-extended-connect line in it
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Net.Sockets;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "text";
string frontPort = args.Length > 1 ? args[1] : "8480";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

if (scenario == "listed")
{
    return await ReportAsync(curl, ["--extended-help"], scenario);
}

bool isEchoServer = scenario == "echo";
string surlPort = await StartWebSocketServerAsync(surl, isEchoServer);
bool isTalkingToSurlDirectly = scenario is "plain" or "direct";
using Process? front = isTalkingToSurlDirectly ? null : await StartFrontAsync(frontPort, surlPort, scenario == "bare");
try
{
    string port = isTalkingToSurlDirectly ? surlPort : frontPort;
    string path = scenario == "missing" ? "missing.txt" : "hello.txt";
    string url = isEchoServer ? $"ws://127.0.0.1:{port}/" : $"ws://127.0.0.1:{port}/{path}";

    List<string> curlArguments = ["-sS", .. OptionsFor(scenario), url];
    int exitCode = await ReportAsync(curl, curlArguments, scenario);
    if (scenario == "sent")
    {
        Console.WriteLine(File.ReadAllLines("ws-front.log").Last());
    }

    return exitCode;
}
finally
{
    if (front is { HasExited: false })
    {
        front.Kill(entireProcessTree: true);
    }
}

static List<string> OptionsFor(string scenario) => scenario switch
{
    "plain" => [],
    "h3" => ["--ws-extended-connect", "h3"],
    "h1" => ["--ws-extended-connect", "h1"],
    "echo" => ["-d", "hello, surl", "--ws-extended-connect", "h2"],
    _ => ["--ws-extended-connect", "h2"],
};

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

// surl-mcp: a WebSocket server on a free port. The echo server sends each message back and closes
// after a second with nothing to do; the other serves hello.txt as one message.
static async Task<string> StartWebSocketServerAsync(McpClient surl, bool isEchoServer)
{
    var arguments = new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "ws://127.0.0.1:0" },
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    };
    if (isEchoServer)
    {
        arguments["arguments"] = new[] { "--ws-echo", "--idle-timeout", "1" };
    }

    CallToolResult started = await surl.CallToolAsync("start_server", arguments);
    string boundUrl = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
    return new Uri(boundUrl).Port.ToString();
}

// The front takes extended CONNECT on frontPort and hands each WebSocket to surl-mcp's server.
static async Task<Process> StartFrontAsync(string frontPort, string surlPort, bool isHidingConnectProtocol)
{
    var startInfo = new ProcessStartInfo("python3") { UseShellExecute = false, RedirectStandardOutput = true };
    startInfo.ArgumentList.Add("ws-h2-front.py");
    startInfo.ArgumentList.Add(frontPort);
    startInfo.ArgumentList.Add(surlPort);
    if (isHidingConnectProtocol)
    {
        startInfo.ArgumentList.Add("--no-connect-protocol");
    }

    Process front = Process.Start(startInfo)!;
    front.BeginOutputReadLine();   // its one start-up line is not the agent's output
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        if (await IsListeningAsync(int.Parse(frontPort)))
        {
            return front;
        }

        await Task.Delay(100);
    }

    throw new InvalidOperationException("the front never listened");
}

static async Task<bool> IsListeningAsync(int port)
{
    try
    {
        using var probe = new TcpClient();
        await probe.ConnectAsync("127.0.0.1", port);
        return true;
    }
    catch (SocketException)
    {
        return false;
    }
}

// Prints what an agent reads in the answer, and exits 1 when the call was a tool error.
static async Task<int> ReportAsync(McpClient curl, List<string> curlArguments, string scenario)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    JsonElement answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text).RootElement;
    JsonElement failure = answer.GetProperty("failure");
    if (failure.ValueKind is not JsonValueKind.Null)
    {
        string failureKind = failure.GetProperty("kind").GetString()!;
        Console.WriteLine(failureKind == "CurlExit" ? $"failure: CurlExit {failure.GetProperty("exitCode")}" : $"failure: {failureKind}");
        string standardError = answer.GetProperty("standardError").GetProperty("content").GetString()!;
        Console.WriteLine(standardError.Trim());
    }
    else
    {
        string standardOutput = answer.GetProperty("standardOutput").GetProperty("content").GetString()!.Replace("\r\n", "\n");
        if (scenario == "listed")
        {
            standardOutput = standardOutput.Split('\n').FirstOrDefault(line => line.StartsWith("ws-extended-connect:"), "no ws-extended-connect line") + "\n";
        }

        Console.Write(standardOutput.EndsWith('\n') ? standardOutput : standardOutput + "\n");
    }

    bool isToolError = result.IsError == true;
    Console.WriteLine($"tool error: {(isToolError ? "yes" : "no")}");
    return isToolError ? 1 : 0;
}
