// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Receives files bigger than 64 KiB over WebSocket with Curl.Api from an in-process Surl.Api server, compares
// each with the original, and reads from the server's log how many frames it sent. Run: dotnet run program.cs
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;
using Surl.Api;
using Surl.Output;

// The server's log, at the verbose level, says how each file was sent. The server writes to it from its
// own threads, so the writer is synchronized and read under the same lock.
var logText = new StringWriter();
TextWriter serverLog = TextWriter.Synchronized(logText);
string ReadServerLog()
{
    lock (serverLog)
    {
        return logText.ToString();
    }
}

Dictionary<string, byte[]> originalsByName = CreateRandomFiles();
var options = new SurlServerOptions
{
    ListenUrls = { "ws://127.0.0.1:0" },
    Log = serverLog,
    LogLevel = LogLevel.Verbose,
};
foreach ((string fileName, byte[] original) in originalsByName)
{
    options.Files[fileName] = original;
}

await using SurlServer server = await SurlServer.StartAsync(options);
await using CurlClient client = CurlClient.Create();
using var timeLimit = new CancellationTokenSource(TimeSpan.FromSeconds(30));

foreach ((string fileName, byte[] original) in originalsByName)
{
    await ReceiveAndCompareAsync(client, server.BoundUrl, fileName, original, timeLimit.Token);
}

// The server's log has one line for each file it sent, with the frame count. The file is sent before the
// line is written, so wait for the last one (5 s at most).
for (int tries = 0; tries < 50; tries++)
{
    bool hasLoggedLastFile = ReadServerLog().Contains("/over-limit.bin as a binary");
    if (hasLoggedLastFile)
    {
        break;
    }

    await Task.Delay(100);
}

IEnumerable<string> sentLines = ReadServerLog()
    .Split('\n')
    .Where(line => line.Contains("Sent "));
foreach (string logLine in sentLines)
{
    string sentAccount = logLine[logLine.IndexOf("Sent ", StringComparison.Ordinal)..];
    Console.WriteLine($"log: {sentAccount.Trim()}");
}

return 0;

// Three files of random bytes, in memory: one well past 64 KiB, one at it, and one a byte over.
static Dictionary<string, byte[]> CreateRandomFiles()
{
    var originalsByName = new Dictionary<string, byte[]>
    {
        ["big.bin"] = new byte[200_000],
        ["at-limit.bin"] = new byte[65_536],
        ["over-limit.bin"] = new byte[65_537],
    };
    var random = new Random(7);
    foreach (byte[] original in originalsByName.Values)
    {
        random.NextBytes(original);
    }

    return originalsByName;
}

static async Task ReceiveAndCompareAsync(CurlClient client, Uri serverUrl, string fileName, byte[] original, CancellationToken timeLimit)
{
    await using CurlWebSocket socket = await client.ConnectWebSocketAsync($"{serverUrl}{fileName}", timeLimit);

    // One receive call returns the whole message, however many frames it crossed in.
    CurlWebSocketMessage file = await socket.ReceiveAsync(timeLimit);
    bool isIdentical = file.Data.Span.SequenceEqual(original);
    Console.WriteLine($"{fileName}: {file.Type}, {file.Data.Length} bytes, identical: {(isIdentical ? "yes" : "no")}");

    // The next message is the server's close.
    CurlWebSocketMessage closing = await socket.ReceiveAsync(timeLimit);
    Console.WriteLine($"{fileName}: then {closing.Type}");
}
