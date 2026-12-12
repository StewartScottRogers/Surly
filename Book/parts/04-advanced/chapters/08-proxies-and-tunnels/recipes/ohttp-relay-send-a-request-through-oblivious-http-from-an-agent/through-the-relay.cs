// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent sends a request as Oblivious HTTP with curl-mcp's curl tool, --ohttp-relay and
// --ohttp-keys. A surl-mcp server is the target; ohttp.py plays the relay and the gateway.
// Run: dotnet run through-the-relay.cs -- <case> <relay port> <gateway port>
//   relay          through the relay, keys fetched from the gateway (the default)
//   keys-file      the keys fetched once into gateway.keys, then read from that file
//   direct         the same URL with no --ohttp-relay
//   inner-status   a file the server does not have, its status printed with -w
//   relay-refuses  a relay path the relay does not serve
//   not-keys       a keys file whose bytes are not a key configuration
//   head           a HEAD request (-I)
//   body           a -d body sent with PUT, then read back through the same pair
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "relay";
string relayPort = args.Length > 1 ? args[1] : "8081";
string gatewayPort = args.Length > 2 ? args[2] : "8082";
string relayUrl = $"http://127.0.0.1:{relayPort}/relay";
string keysUrl = $"http://127.0.0.1:{gatewayPort}/ohttp-keys";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

string serverPort = await StartTargetServerAsync(surl);
using Process gateway = await StartOhttpServerAsync(["gateway", gatewayPort, "--host", $"surl.test=127.0.0.1:{serverPort}"]);
using Process relay = await StartOhttpServerAsync(["relay", relayPort, $"http://127.0.0.1:{gatewayPort}/gateway"]);
try
{
    if (scenario == "keys-file")
    {
        await CallCurlAsync(curl, ["-sS", "-o", "gateway.keys", keysUrl]);
        Console.WriteLine("keys saved in gateway.keys");
    }

    int logLinesBefore = ReadLogLines().Length;
    CallToolResult result = await CallCurlAsync(curl, ArgumentsFor(scenario, relayUrl, keysUrl));
    JsonElement answer = ReadJsonAnswer(result);
    JsonElement failure = answer.GetProperty("failure");
    bool hasFailed = failure.ValueKind is not JsonValueKind.Null;
    if (hasFailed)
    {
        PrintFailure(answer, failure);
        return ReportToolError(result);
    }

    if (scenario == "body")
    {
        // The body went in with the first call; a second call through the same pair reads it back.
        PrintWhatTheServersSaw(logLinesBefore);
        result = await CallCurlAsync(curl, ArgumentsFor("body-readback", relayUrl, keysUrl));
        answer = ReadJsonAnswer(result);
    }

    string standardOutput = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    Console.Write(standardOutput.Replace("\r\n", "\n"));
    if (scenario != "body")
    {
        PrintWhatTheServersSaw(logLinesBefore);
    }

    return ReportToolError(result);
}
finally
{
    // Stop only the two servers this program started, by their own process handles.
    relay.Kill(entireProcessTree: true);
    gateway.Kill(entireProcessTree: true);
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

// surl-mcp: the target, on a port the system picks, holding one file in memory.
static async Task<string> StartTargetServerAsync(McpClient surl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["arguments"] = new[] { "--allow-uploads", "--allow-anonymous" },
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });
    string boundUrl = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
    return new Uri(boundUrl).Port.ToString();
}

// ohttp.py writes one "Oblivious HTTP ... on" line once it listens; nothing is sent before that line.
static async Task<Process> StartOhttpServerAsync(string[] ohttpArguments)
{
    var startInfo = new ProcessStartInfo("python3", ["ohttp.py", .. ohttpArguments])
    {
        RedirectStandardOutput = true,
        UseShellExecute = false,
    };
    Process server = Process.Start(startInfo)!;
    string? firstLine = await server.StandardOutput.ReadLineAsync();
    if (firstLine is null)
    {
        Console.WriteLine($"ohttp.py {ohttpArguments[0]} ended without listening");
    }

    return server;
}

// curl-mcp's transfer has no field for Oblivious HTTP, so the curl tool takes curl's own options.
static List<string> ArgumentsFor(string scenario, string relayUrl, string keysUrl)
{
    string relayAddress = scenario == "relay-refuses" ? relayUrl.Replace("/relay", "/nothing") : relayUrl;
    string keysSource = scenario switch
    {
        "keys-file" => "gateway.keys",
        "not-keys" => "not-keys.txt",
        _ => keysUrl,
    };
    string file = scenario switch
    {
        "inner-status" => "missing.txt",
        "body" or "body-readback" => "note.txt",
        _ => "hello.txt",
    };

    List<string> curlArguments = ["-sS", "-A", "my-agent", "-H", "X-Secret: s3cret"];
    switch (scenario)
    {
        case "inner-status":
            curlArguments.AddRange(["-o", "response.txt", "-w", "%{response_code}\n"]);
            break;
        case "head":
            curlArguments.Add("-I");
            break;
        case "body":
            curlArguments.AddRange(["-o", "response.txt", "-X", "PUT", "-d", "name=ada"]);
            break;
    }

    if (scenario != "direct")
    {
        curlArguments.AddRange(["--ohttp-relay", relayAddress, "--ohttp-keys", keysSource]);
    }

    curlArguments.Add($"http://surl.test/{file}");
    return curlArguments;
}

static async Task<CallToolResult> CallCurlAsync(McpClient curl, List<string> curlArguments)
{
    return await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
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

// Each of the two servers appends one line to ohttp.log for every request it sees.
static void PrintWhatTheServersSaw(int logLinesBefore)
{
    IEnumerable<string> newLines = ReadLogLines().Skip(logLinesBefore);
    foreach (string line in newLines)
    {
        Console.WriteLine(line);
    }
}

static string[] ReadLogLines()
{
    bool hasLog = File.Exists("ohttp.log");
    return hasLog ? File.ReadAllLines("ohttp.log") : [];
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
