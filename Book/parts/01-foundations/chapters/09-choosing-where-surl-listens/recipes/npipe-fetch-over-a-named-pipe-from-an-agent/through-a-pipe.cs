// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent fetches a file through a Windows named pipe with curl-mcp's curl tool. surl-mcp has no
// named-pipe listener, so a relay in this program plays the Windows service: it makes the pipe and
// carries each connection to the TCP port of a surl-mcp server.
// Run: dotnet run through-a-pipe.cs -- <case>
//   fetch               fetch hello.txt through the pipe, with the pipe listed in CURL_MCP_SOCKETS (the default)
//   unlisted            the same request with CURL_MCP_SOCKETS not set
//   other-pipe          the pipe is listed, the request names a different one
//   wildcard            list the pipe with a trailing * instead of its exact name
//   transfer            fetch the server's URL with the transfer tool, which has no pipe field (no relay runs)
//   nothing-listening   open a pipe that nothing has made
//   bare-name           give the pipe's name without \\.\pipe\
#:package ModelContextProtocol.Core@2.4.0

using System.IO.Pipes;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "fetch";

// surl-mcp: a server on a free TCP port, holding one file in memory.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", new() { ["SURL_MCP_ROOT"] = workingFolder });
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello over a pipe\n" },
});
Uri serverUrl = new(started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!);

// The pipe takes its name from the server's port, so cases that run together never share one.
string pipeName = $"surly-{serverUrl.Port}";
string pipePath = $@"\\.\pipe\{pipeName}";

// curl-mcp refuses any pipe not listed in CURL_MCP_SOCKETS: ';' between entries on Windows, each an
// exact name or a name ending in *.
var curlEnvironment = new Dictionary<string, string?> { ["CURL_MCP_ROOT"] = workingFolder };
string socketsList = scenario switch
{
    "unlisted" => "",
    "wildcard" => $@"\\.\pipe\surly-*",
    "other-pipe" => $@"\\.\pipe\surly-other-{serverUrl.Port}",
    _ => pipePath,
};
if (socketsList != "")
{
    curlEnvironment["CURL_MCP_SOCKETS"] = socketsList;
}

await using McpClient curl = await StartHostAsync("curl-mcp", curlEnvironment);

using var relayStop = new CancellationTokenSource();
Task relay = Task.CompletedTask;
bool hasService = scenario is not ("nothing-listening" or "transfer");
if (hasService)
{
    relay = StartRelay(pipeName, serverUrl.Port, relayStop.Token);
}

int exitCode;
try
{
    exitCode = scenario == "transfer"
        ? await FetchWithTransferToolAsync(curl, new Uri(serverUrl, "hello.txt").ToString())
        : await FetchThroughPipeAsync(curl, scenario == "bare-name" ? pipeName : pipePath);
}
finally
{
    relayStop.Cancel();
    await relay;
}

return exitCode;

static async Task<McpClient> StartHostAsync(string command, Dictionary<string, string?> environment)
{
    var transportOptions = new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = environment,
    };
    return await McpClient.CreateAsync(new StdioClientTransport(transportOptions));
}

// curl-mcp's curl tool takes curl's own --npipe. The URL's host and port are only names in the request.
static async Task<int> FetchThroughPipeAsync(McpClient curl, string pipePath)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "-S", "--npipe", pipePath, "-w", "%{http_code}\n", "http://localhost/hello.txt" },
    });

    JsonElement answer = ReadJsonAnswer(result);
    JsonElement failure = answer.GetProperty("failure");
    if (failure.ValueKind is not JsonValueKind.Null)
    {
        Console.WriteLine($"failure: {failure.GetProperty("kind")}");
        Console.WriteLine(failure.GetProperty("text").GetString()!.Replace("\r\n", "\n"));
        return 1;
    }

    Console.Write(answer.GetProperty("standardOutput").GetProperty("content").GetString()!.Replace("\r\n", "\n"));
    return 0;
}

// transfer describes a request by fields, and none of them is a pipe: it connects over TCP.
static async Task<int> FetchWithTransferToolAsync(McpClient curl, string fileUrl)
{
    CallToolResult result = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = fileUrl });
    JsonElement answer = ReadJsonAnswer(result);
    Console.WriteLine($"status: {answer.GetProperty("statusCode")}");
    return 0;
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

static Task StartRelay(string pipeName, int serverPort, CancellationToken stop)
{
    NamedPipeServerStream firstInstance = NewPipeInstance(pipeName);
    return RelayEachConnectionAsync(firstInstance, pipeName, serverPort, stop);
}

static NamedPipeServerStream NewPipeInstance(string pipeName) =>
    new(pipeName, PipeDirection.InOut, NamedPipeServerStream.MaxAllowedServerInstances, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);

static async Task RelayEachConnectionAsync(NamedPipeServerStream pipe, string pipeName, int serverPort, CancellationToken stop)
{
    try
    {
        while (true)
        {
            await pipe.WaitForConnectionAsync(stop);
            await RelayOneConnectionAsync(pipe, serverPort, stop);
            pipe = NewPipeInstance(pipeName);
        }
    }
    catch (OperationCanceledException)
    {
        // The test is over: the relay stops listening.
    }
    finally
    {
        pipe.Dispose();
    }
}

static async Task RelayOneConnectionAsync(NamedPipeServerStream pipe, int serverPort, CancellationToken stop)
{
    using (pipe)
    using (var toServer = new TcpClient())
    {
        await toServer.ConnectAsync(IPAddress.Loopback, serverPort, stop);
        NetworkStream serverStream = toServer.GetStream();

        Task requestToServer = pipe.CopyToAsync(serverStream, stop);
        Task answerToClient = serverStream.CopyToAsync(pipe, stop);
        try
        {
            // The server ends its side when its answer is complete: let the client read all of it, then close the pipe.
            await Task.WhenAny(requestToServer, answerToClient);
            await answerToClient;
            pipe.WaitForPipeDrain();
        }
        catch (IOException)
        {
            // The client closed the pipe or the server dropped the connection mid-way: this connection is over.
        }
    }
}
