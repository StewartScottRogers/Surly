// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Uploads a file with Curl.Api to a Surl.Api server that refuses uploads, then prints both sides:
// what the client sent and the server answered, from RecordExchanges, and why, from the server's log.
// Run: dotnet run both-sides.cs [-- <case>]
//   refused    log in with Digest; the server was not given AllowUploads (the default)
//   no-login   the same upload with no login
//   allowed    log in with Digest; the server allows uploads
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Diagnostics;
using System.Text;
using Curl.Api;
using Curl.Api.Options.Authentication;
using Surl.Api;
using Surl.Output;

string scenario = args.Length > 0 ? args[0] : "refused";

// The server: one account, every exchange recorded, and the verbose log kept in memory.
var serverLog = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    RecordExchanges = true,
    AllowUploads = scenario == "allowed",
    Log = TextWriter.Synchronized(serverLog),
    LogLevel = LogLevel.Verbose,
};
options.Accounts.Add(new SurlAccount("alice", "s3cret"));
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
SurlServer server = await SurlServer.StartAsync(options);

bool shouldLogIn = scenario != "no-login";
CurlRequest upload = BuildUpload($"{server.BoundUrl}notes.txt", shouldLogIn);
await using (CurlClient client = CurlClient.Create())
{
    CurlResponse response = await client.SendAsync(upload, CancellationToken.None);
    await response.Body.DisposeAsync();
    Console.WriteLine($"PUT /notes.txt: {response.StatusCode} {response.ReasonPhrase}");
}

// Both sides, from the server's record: each request head received and each status line sent.
await WaitForEveryExchangeToEndAsync(server);
foreach (SurlExchangeRecord exchange in server.Exchanges)
{
    PrintExchangeHeads(exchange);
}

// Why, from the server's verbose log. Read it once the server has stopped, when the last lines are in.
await server.StopAsync();
PrintTellingLogLines(serverLog.ToString());

return 0;

// The client: a PUT of a small file, with a Digest login unless the case says otherwise.
static CurlRequest BuildUpload(string uploadUrl, bool shouldLogIn)
{
    var upload = new CurlRequest(HttpMethod.Put, uploadUrl) { Body = "my notes\n"u8.ToArray() };
    if (!shouldLogIn)
    {
        return upload;
    }

    var digestLogin = new CurlAuthenticationOptions
    {
        UserName = "alice",
        Password = "s3cret",
        HttpAuthentication = HttpAuthenticationMethods.Digest,
    };
    return upload with { Authentication = digestLogin };
}

static void PrintExchangeHeads(SurlExchangeRecord exchange)
{
    Console.WriteLine($"exchange {exchange.ExchangeId}:");
    foreach (SurlExchangeChunk chunk in exchange.Chunks)
    {
        PrintChunkIfHead(chunk);
    }
}

static void PrintChunkIfHead(SurlExchangeChunk chunk)
{
    string[] chunkLines = Encoding.UTF8.GetString(chunk.Bytes.Span).Split("\r\n");
    bool wasReceived = chunk.Direction == SurlExchangeDirection.Received;
    string headStart = wasReceived ? "PUT " : "HTTP/";
    bool isHead = chunkLines[0].StartsWith(headStart);
    if (!isHead)
    {
        return;
    }

    IEnumerable<string> summary = TellingHeaders(chunkLines).Prepend(chunkLines[0]);
    string side = wasReceived ? "client sent" : "server sent";
    Console.WriteLine($"  {side}: {string.Join(" | ", summary)}");
}

// The headers that explain the outcome: the login the client sent, cut at its first comma,
// and the methods the server allows.
static IEnumerable<string> TellingHeaders(string[] chunkLines) =>
    chunkLines
        .Where(headLine => headLine.StartsWith("Authorization: ") || headLine.StartsWith("Allow: "))
        .Select(headLine => headLine.StartsWith("Authorization: ") ? headLine.Split(',')[0] : headLine);

static void PrintTellingLogLines(string logText)
{
    IEnumerable<string> tellingLines = logText
        .Split('\n')
        .Select(logLine => logLine.TrimEnd('\r'))
        .Where(IsTellingLogLine);
    foreach (string logLine in tellingLines)
    {
        Console.WriteLine($"log: {logLine}");
    }
}

static bool IsTellingLogLine(string logLine) =>
    logLine.Contains("* PUT /notes.txt:")
    || logLine.Contains("* Login ")
    || logLine.Contains("< Authorization:");

// The server records an exchange a moment after the client has gone, so wait (at most 10 s) until
// every exchange it started has ended before reading the record.
static async Task WaitForEveryExchangeToEndAsync(SurlServer server)
{
    var startedQuery = new SurlEventQuery { Kind = SurlEventKind.ExchangeStarted };
    var endedQuery = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded };
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        bool hasEveryExchangeEnded = server.FindEvents(endedQuery).Count >= server.FindEvents(startedQuery).Count;
        if (hasEveryExchangeEnded)
        {
            return;
        }

        await Task.Delay(100);
    }
}
