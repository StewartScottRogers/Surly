// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts a SignalR hub with surl-mcp and streams items from it with curl-mcp, over the official MCP SDK.
// Run: dotnet run program.cs -- <case>
//   stream          stream Count with 5, then ask the hub what it saw (the default)
//   empty           stream Count with 0
//   unknown-method  stream a method the hub does not have
//   wrong-type      invoke Count as an ordinary call, then stream Echo
//   invalid-arg     stream Count with -1
//   refused         stream from a hub that allows no anonymous client
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const int OrdinaryInvocation = 1;
const int StreamInvocation = 4;

string scenario = args.Length > 0 ? args[0] : "stream";
bool isTheSolution = scenario == "stream";
bool shouldAllowAnonymous = scenario != "refused";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// A hub on a free port. --allow-anonymous is surl's own option, passed in arguments; refused leaves it out.
var startArguments = new Dictionary<string, object?> { ["listen_urls"] = new[] { "signalr://127.0.0.1:0" } };
if (shouldAllowAnonymous)
{
    startArguments["arguments"] = new[] { "--allow-anonymous" };
}

CallToolResult started = await surl.CallToolAsync("start_server", startArguments);
JsonElement hub = started.StructuredContent!.Value;
string serverId = hub.GetProperty("server_id").GetString()!;
string hubUrl = hub.GetProperty("bound_urls")[0].GetString()!;
if (isTheSolution)
{
    // The warning surl prints for the loosening comes back with the start.
    Console.WriteLine(hub.GetProperty("log_lines")[0].GetString());
}

bool didAnyCallFail = false;
switch (scenario)
{
    case "empty":
        await CallTheHubAsync(StreamInvocation, "Count", "[0]");
        break;
    case "unknown-method":
        await CallTheHubAsync(StreamInvocation, "Shout", "[]");
        break;
    case "wrong-type":
        await CallTheHubAsync(OrdinaryInvocation, "Count", "[3]");
        await CallTheHubAsync(StreamInvocation, "Echo", "[\"hi\"]");
        break;
    case "invalid-arg":
        await CallTheHubAsync(StreamInvocation, "Count", "[-1]");
        break;
    default:
        await CallTheHubAsync(StreamInvocation, "Count", "[5]");
        break;
}

if (isTheSolution)
{
    await PrintWhatTheHubSawAsync();
}

return didAnyCallFail ? 1 : 0;

async Task<McpClient> StartHostAsync(string command, string rootVariable)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = workingFolder },
    });
    return await McpClient.CreateAsync(transport);
}

// What the hub saw: one exchange for the negotiate request and one for the WebSocket that carried the stream.
async Task PrintWhatTheHubSawAsync()
{
    CallToolResult result = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_started" },
    });
    List<JsonElement> startedExchanges = result.StructuredContent!.Value
        .GetProperty("events")
        .EnumerateArray()
        .ToList();
    Console.WriteLine($"hub saw {startedExchanges.Count} exchanges, scheme {startedExchanges.First().GetProperty("scheme")}");
}

// The curl tool runs curl's own arguments: -d is the one message sent after the handshake, a stream
// invocation (type 4) or an ordinary one (type 1); -s keeps the progress meter out of the answer.
async Task CallTheHubAsync(int messageType, string target, string hubArguments)
{
    string invocation = $$"""{"type":{{messageType}},"target":"{{target}}","arguments":{{hubArguments}}}""";
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "-S", "-d", invocation, hubUrl },
    });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement curlAnswer = JsonDocument.Parse(answerText).RootElement;
    JsonElement exitCode = curlAnswer.GetProperty("exitCode");
    string outputAsJson = curlAnswer.GetProperty("standardOutput").GetProperty("content").GetRawText();
    string errorText = curlAnswer.GetProperty("standardError").GetProperty("content").GetString()!.TrimEnd();
    string errorShown = errorText == "" ? "" : $", error {errorText}";
    bool didTheToolFail = result.IsError == true;
    string toolError = didTheToolFail ? "yes" : "no";
    Console.WriteLine($"{target}: exit {exitCode}, output {outputAsJson}{errorShown}, tool error {toolError}");
    didAnyCallFail |= didTheToolFail;
}
