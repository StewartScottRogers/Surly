// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Opens a WebSocket to an in-process server with Curl.Api, receives the file it sends as one message,
// and closes. Run: dotnet run program.cs [-- <case>]
//   receive   ReceiveAsync for the file, then for the server's close, then CloseAsync (the default)
//   read-all  ReadMessagesAsync, which stops after the server's close
//   recorded  what the server recorded from the client after it closed
//   no-close  the same, when the program disposes the socket without CloseAsync
//   missing   a path the server does not have
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Security.Cryptography;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string caseName = args.Length > 0 ? args[0] : "receive";

// The server: a 100,000-byte file, sent whole as one message to whoever opens a WebSocket on its path.
byte[] report = new byte[100_000];
new Random(7).NextBytes(report);
var options = new SurlServerOptions { ListenUrls = { "ws://127.0.0.1:0" }, RecordExchanges = true };
options.Files["report.bin"] = report;
await using SurlServer server = await SurlServer.StartAsync(options);
await using CurlClient client = CurlClient.Create();
string path = caseName == "missing" ? "missing.bin" : "report.bin";

// Every call gets a bound: a server that never answers fails the program instead of hanging it.
using var timeLimit = new CancellationTokenSource(TimeSpan.FromSeconds(30));
try
{
    await using CurlWebSocket socket = await client.ConnectWebSocketAsync($"{server.BoundUrl}{path}", timeLimit.Token);
    if (caseName == "read-all")
    {
        await ReadEveryMessageAsync(socket, timeLimit.Token);
    }
    else
    {
        bool shouldClose = caseName != "no-close";
        await ReceiveFileThenCloseAsync(socket, report, shouldClose, timeLimit.Token);
    }
}
catch (CurlException refused)
{
    Console.WriteLine($"refused: {refused.Code} ({(int)refused.Code})");
    return 1;
}

if (caseName is "recorded" or "no-close")
{
    await PrintLastFrameServerReceivedAsync(server);
}

return 0;

static async Task ReadEveryMessageAsync(CurlWebSocket socket, CancellationToken cancellationToken)
{
    await foreach (CurlWebSocketMessage message in socket.ReadMessagesAsync(cancellationToken))
    {
        Console.WriteLine($"message: {message.Type}, {message.Data.Length} bytes");
    }

    Console.WriteLine("enumeration ended");
}

static async Task ReceiveFileThenCloseAsync(
    CurlWebSocket socket, byte[] report, bool shouldClose, CancellationToken cancellationToken)
{
    CurlWebSocketMessage file = await socket.ReceiveAsync(cancellationToken);
    bool isSameFile = SHA256.HashData(file.Data.Span).SequenceEqual(SHA256.HashData(report));
    Console.WriteLine($"message: {file.Type}, {file.Data.Length} bytes, same SHA-256: {(isSameFile ? "yes" : "no")}");

    CurlWebSocketMessage next = await socket.ReceiveAsync(cancellationToken);
    string closeStatus = next.CloseStatus?.ToString() ?? "none";
    Console.WriteLine($"then: {next.Type}, status {closeStatus}");

    if (!shouldClose)
    {
        return;
    }

    // Answer the server's close with ours: 1000 is a normal closure.
    await socket.CloseAsync(1000, "done", cancellationToken);
    Console.WriteLine("closed: 1000 done");
}

// The last bytes the server received from the client, once the exchange has ended (5 s at most).
// A close frame starts 0x88 (final, opcode 8); the next byte has the mask bit, as every client frame must.
static async Task PrintLastFrameServerReceivedAsync(SurlServer server)
{
    var endedQuery = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded };
    for (int attempt = 0; attempt < 50 && server.FindEvents(endedQuery).Count == 0; attempt++)
    {
        await Task.Delay(100);
    }

    SurlExchangeRecord exchange = server.Exchanges.Last();
    byte[] lastReceived = exchange.Chunks
        .Last(chunk => chunk.Direction == SurlExchangeDirection.Received)
        .Bytes
        .ToArray();
    Console.WriteLine($"server's last received from the client: {DescribeFrame(lastReceived)}");
}

static string DescribeFrame(byte[] frame)
{
    bool isCloseFrame = frame[0] == 0x88;
    if (!isCloseFrame)
    {
        return "not a close frame";
    }

    bool isMasked = (frame[1] & 0x80) != 0;
    return $"a close frame, masked: {(isMasked ? "yes" : "no")}";
}
