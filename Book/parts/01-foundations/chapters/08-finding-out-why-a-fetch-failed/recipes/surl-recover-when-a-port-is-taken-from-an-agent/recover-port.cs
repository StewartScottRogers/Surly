// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent asks surl-mcp for a fixed port; if start_server is refused because the port is taken,
// it reads the exit code and starts again on port 0. Run: dotnet run recover-port.cs -- [case]
//   taken   another listener holds the port first (the default)
//   free    nothing holds it
//   bad     the port is 70000, which is no port at all
#:package ModelContextProtocol.Core@2.4.0

using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const int BindFailedExitCode = 45;

string scenario = args.Length > 0 ? args[0] : "taken";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// The fixed port the agent was told to use. In "taken", something else, a plain TcpListener, holds it.
var portHolder = new TcpListener(IPAddress.Loopback, 0);
portHolder.Start();
int fixedPort = scenario == "bad" ? 70000 : ((IPEndPoint)portHolder.LocalEndpoint).Port;
if (scenario != "taken")
{
    portHolder.Stop();
}

CallToolResult started = await StartServerAsync(surl, fixedPort);
if (started.IsError == true)
{
    int refusalExitCode = PrintRefusal(started);
    if (refusalExitCode != BindFailedExitCode)
    {
        return 1;   // not a taken port: port 0 would not fix it
    }

    // 45, BindFailed: start again on port 0; bound_urls says which port the system chose.
    started = await StartServerAsync(surl, 0);
}

string serverUrl = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
int boundPort = new Uri(serverUrl).Port;
Console.WriteLine($"start_server: bound {DescribeBoundPort(boundPort, fixedPort)}");

// The server is up wherever it landed: fetch the file from the URL it bound.
await FetchFileAsync(curl, serverUrl + "hello.txt");
portHolder.Stop();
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

// start_server on the loopback address and the given port, with one file in memory.
static async Task<CallToolResult> StartServerAsync(McpClient surl, int port)
{
    return await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { $"http://127.0.0.1:{port}" },
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });
}

// A refused start is a tool error carrying surl's exit code, its name, and surl's message as text.
static int PrintRefusal(CallToolResult started)
{
    JsonElement refusal = started.StructuredContent!.Value;
    JsonElement exitCode = refusal.GetProperty("exit_code");
    string surlMessage = started.Content.OfType<TextContentBlock>().Single().Text;
    Console.WriteLine($"start_server: tool error, exit_code {exitCode} ({refusal.GetProperty("exit_code_name")})");
    Console.WriteLine($"  {surlMessage}");
    return exitCode.GetInt32();
}

static string DescribeBoundPort(int boundPort, int portAskedFor)
{
    if (boundPort == portAskedFor)
    {
        return "the port asked for";
    }

    bool isARealPort = boundPort > 0;
    return isARealPort ? "another port, not 0" : "another port, 0";
}

// curl-mcp answers in text, as JSON.
static async Task FetchFileAsync(McpClient curl, string fileUrl)
{
    var transferArguments = new Dictionary<string, object?> { ["url"] = fileUrl };
    CallToolResult fetched = await curl.CallToolAsync("transfer", transferArguments);
    string answerText = fetched.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;

    string body = answer.GetProperty("body").GetProperty("content").GetString()!;
    Console.Write($"transfer: {answer.GetProperty("statusCode")}, {body}");
}
