// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Starts surl as an MCP server program over standard input and output, from .NET.
// Run: dotnet run start-over-stdio.cs -- <case>
//   call         Curl.Api starts surl and calls read_file (the default)
//   list         the same URL with no Body: the tool list
//   no-login     list, with an account given to surl and no --allow-anonymous
//   write        call write_file without --allow-uploads
//   upload       call write_file with --allow-uploads
//   missing      an mcp+stdio URL naming a program that does not exist
//   by-hand      the program starts surl itself and speaks JSON-RPC on its pipes
//   in-process   ask Surl.Api to host mcp+stdio:
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

const string ReadFileCall = """{"name":"read_file","arguments":{"path":"hello.txt"}}""";
const string WriteFileCall = """{"name":"write_file","arguments":{"path":"notes.txt","text":"written over stdio\n"}}""";

string scenario = args.Length > 0 ? args[0] : "call";

if (scenario == "in-process")
{
    return await TryToHostItInProcessAsync();
}

if (scenario == "by-hand")
{
    return await SpeakJsonRpcByHandAsync();
}

// The URL names the program and, after ?, its arguments split at &. The Body, if any, is the tools/call.
string serverUrl = scenario switch
{
    "no-login" => "mcp+stdio://localhost/surl?--directory&site&--user&alice:secret&mcp+stdio:",
    "upload" => "mcp+stdio://localhost/surl?--directory&site&--allow-uploads&mcp+stdio:",
    "missing" => "mcp+stdio://localhost/no-such-server?mcp+stdio:",
    _ => "mcp+stdio://localhost/surl?--directory&site&mcp+stdio:",
};
CurlRequest request = scenario switch
{
    "call" => new CurlRequest(HttpMethod.Post, serverUrl) { Body = Encoding.UTF8.GetBytes(ReadFileCall) },
    "write" or "upload" => new CurlRequest(HttpMethod.Post, serverUrl) { Body = Encoding.UTF8.GetBytes(WriteFileCall) },
    _ => new CurlRequest(HttpMethod.Get, serverUrl),
};

await using CurlClient client = CurlClient.Create();
using var timeLimit = new CancellationTokenSource(TimeSpan.FromSeconds(20));
try
{
    CurlResponse response = await client.SendAsync(request, timeLimit.Token);
    await using Stream body = response.Body;
    using var reader = new StreamReader(body);
    Console.Write(await reader.ReadToEndAsync());
    return 0;
}
catch (CurlException failure)
{
    Console.WriteLine($"refused: {failure.Code} ({(int)failure.Code}): {failure.Message}");
    return (int)failure.Code;
}

static async Task<int> TryToHostItInProcessAsync()
{
    try
    {
        await using SurlServer server = await SurlServer.StartAsync(new SurlServerOptions { ListenUrls = { "mcp+stdio:" } });
        return 0;
    }
    catch (SurlServerStartException failure)
    {
        Console.WriteLine($"start refused: {failure.ExitCode} ({(int)failure.ExitCode})");
        Console.WriteLine(failure.Message);
        return (int)failure.ExitCode;
    }
}

// The program as the MCP client: it starts surl with mcp+stdio: and writes one JSON-RPC message a line.
static async Task<int> SpeakJsonRpcByHandAsync()
{
    var startInfo = new ProcessStartInfo("surl")
    {
        ArgumentList = { "--directory", "site", "mcp+stdio:" },
        RedirectStandardInput = true,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
    };
    using Process surl = Process.Start(startInfo)!;
    Task<string> surlLog = surl.StandardError.ReadToEndAsync();
    surl.StandardInput.AutoFlush = true;

    int requestId = 0;
    async Task<JsonNode> AskAsync(string method, string parameters)
    {
        requestId++;
        await surl.StandardInput.WriteLineAsync($$"""{"jsonrpc":"2.0","id":{{requestId}},"method":"{{method}}","params":{{parameters}}}""");
        string? answerLine = await surl.StandardOutput.ReadLineAsync();
        if (answerLine is null)
        {
            throw new InvalidOperationException("surl closed its output");
        }

        return JsonNode.Parse(answerLine)!;
    }

    JsonNode initializeAnswer = await AskAsync("initialize", """{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"test","version":"1"}}""");
    Console.WriteLine($"server: {initializeAnswer["result"]!["serverInfo"]!["name"]}");
    await surl.StandardInput.WriteLineAsync("""{"jsonrpc":"2.0","method":"notifications/initialized"}""");
    JsonNode pingAnswer = await AskAsync("ping", "{}");
    Console.WriteLine($"ping: {pingAnswer["result"]!.ToJsonString()}");

    // Closing surl's input ends the session; surl exits on its own.
    surl.StandardInput.Close();
    await surl.WaitForExitAsync();
    Console.WriteLine($"surl exited {surl.ExitCode}");
    string logText = await surlLog;
    Console.WriteLine($"surl's log: {logText.Trim()}");
    return 0;
}
