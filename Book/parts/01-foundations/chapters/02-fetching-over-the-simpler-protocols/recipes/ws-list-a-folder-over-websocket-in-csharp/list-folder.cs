// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Lists a folder of an in-process server over WebSocket with Curl.Api, and shows what happens when the
// server has listings off.
// Run: dotnet run list-folder.cs [-- <path>... | off | log]
//   (no argument) the root
//   <path>...     these paths, one connection each, such as notes/ notes, hello.txt, .secret or nowhere/
//   off           the root of a server without ListDirectories
//   log           the server's own account of the listing it sent
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Output;

string scenario = args.Length > 0 ? args[0] : "";
bool isRootOnly = scenario is "off" or "log" or "";

var serverLog = new StringWriter();
await using SurlServer server = await SurlServer.StartAsync(CreateServerWithFolder(shouldListDirectories: scenario != "off", serverLog));
await using CurlClient client = CurlClient.Create();

string[] paths = isRootOnly ? [""] : args;
foreach (string path in paths)
{
    await ListOverWebSocketAsync(client, server.BoundUrl, path);
}

if (scenario == "log")
{
    PrintLoggedTextMessages(serverLog.ToString());
}

return 0;

static SurlServerOptions CreateServerWithFolder(bool shouldListDirectories, TextWriter serverLog)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "ws://127.0.0.1:0" },
        ListDirectories = shouldListDirectories,
        Log = serverLog,
        LogLevel = LogLevel.Verbose,
    };
    options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
    options.Files["notes/today.txt"] = "nothing happened\n"u8.ToArray();
    options.Files[".secret"] = "not for you\n"u8.ToArray();
    return options;
}

// One connection per path: the first message, shown on one line, then the kind of message after it.
static async Task ListOverWebSocketAsync(CurlClient client, Uri serverUrl, string path)
{
    try
    {
        await using CurlWebSocket socket = await client.ConnectWebSocketAsync($"{serverUrl}{path}", CancellationToken.None);
        CurlWebSocketMessage firstMessage = await socket.ReceiveAsync(CancellationToken.None);
        Console.WriteLine($"/{path}: {firstMessage.Type}, {firstMessage.Text!.Replace("\n", "|")}");
        CurlWebSocketMessage followingMessage = await socket.ReceiveAsync(CancellationToken.None);
        Console.WriteLine($"then: {followingMessage.Type}");
    }
    catch (CurlException refused)
    {
        Console.WriteLine($"/{path}: refused, {refused.Code} ({(int)refused.Code})");
    }
}

static void PrintLoggedTextMessages(string serverLogText)
{
    IEnumerable<string> textMessageLines = serverLogText
        .Split('\n')
        .Where(line => line.Contains("as a text message"));
    foreach (string logLine in textMessageLines)
    {
        string message = logLine[(logLine.IndexOf('*') + 2)..];
        Console.WriteLine(message.TrimEnd());
    }
}
