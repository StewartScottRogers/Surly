// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An in-house protocol served by Surl.Api: a small line echo server, plugged in as the scheme echo://,
// gets Surl's listeners, limits, events, recording and faults. A TcpClient plays the app.
// Run: dotnet run own-protocol.cs [-- <case>]
//   (no argument)  one session: a line echoed, QUIT answered BYE; then what the server recorded
//   events         the same session, then its exchange_ended event
//   fault          a drop rule, once, on the echo listener: two sessions
//   limit          --max-line 16, and a line longer than that
//   idle           IdleTimeout of one second, and a client silent for longer
//   taken          the custom server registered as http, a scheme Surl serves
#:package Surly.Surl.Api@0.4.0-preview.35

using System.Net.Sockets;
using System.Text;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "session";

// The echo server on a free port, beside nothing else, with every exchange recorded. The taken case
// registers it for http instead, a scheme Surl serves itself.
string registeredScheme = scenario == "taken" ? "http" : "echo";
var options = new SurlServerOptions { ListenUrls = { "echo://127.0.0.1:0" }, RecordExchanges = true };
options.ProtocolServers.Add(new SurlProtocolServer(registeredScheme, services => new EchoServer()));
if (scenario == "fault")
{
    options.Faults.Add(SurlFault.DropConnection() with { Listener = "echo://127.0.0.1:0", Times = 1 });
}

if (scenario == "limit")
{
    options.AdditionalArguments.Add("--max-line");
    options.AdditionalArguments.Add("16");
}

if (scenario == "idle")
{
    options.IdleTimeout = TimeSpan.FromSeconds(1);
}

SurlServer server;
try
{
    server = await SurlServer.StartAsync(options);
}
catch (ArgumentException refusal)
{
    Console.WriteLine($"refused: {refusal.Message}");
    return 1;
}

await using (server)
{
    switch (scenario)
    {
        case "session":
            await ShowWhatTheServerRecordedAsync(server);
            break;
        case "events":
            await ShowTheExchangeEndedEventAsync(server);
            break;
        case "fault":
            await ShowTheFirstSessionDroppedAsync(server);
            break;
        case "limit":
            Console.Write(await RunSessionAsync(server, "short line\r\nthis line is longer than sixteen bytes\r\nQUIT\r\n"));
            break;
        case "idle":
            await ShowASilentClientTimedOutAsync(server);
            break;
    }
}

return 0;

static async Task ShowWhatTheServerRecordedAsync(SurlServer server)
{
    await RunOneSessionUntilItEndsAsync(server);
    SurlExchangeRecord record = server.Exchanges.Single();
    Console.WriteLine($"recorded {record.Scheme} exchange: client sent {ShowLineEndings(record.Received)}, server sent {ShowLineEndings(record.Sent)}");
}

static async Task ShowTheExchangeEndedEventAsync(SurlServer server)
{
    ExchangeEndedEvent ended = await RunOneSessionUntilItEndsAsync(server);
    Console.WriteLine($"exchange {ended.ExchangeId} ended: {ended.ReceivedByteCount} bytes received, {ended.SentByteCount} sent");
}

static async Task ShowTheFirstSessionDroppedAsync(SurlServer server)
{
    string firstReply = await RunSessionAsync(server, "hello\r\nQUIT\r\n");
    Console.WriteLine($"first session: {DescribeReply(firstReply)}");
    Console.Write($"second session: {await RunSessionAsync(server, "hello\r\nQUIT\r\n")}");
}

static async Task ShowASilentClientTimedOutAsync(SurlServer server)
{
    string lateReply = await RunSessionAsync(server, "hello\r\nQUIT\r\n", silenceBeforeSending: TimeSpan.FromSeconds(3));
    Console.WriteLine($"after 3 s of silence: {DescribeReply(lateReply)}");
}

// The session's ExchangeEnded event comes once the server has finished recording it.
static async Task<ExchangeEndedEvent> RunOneSessionUntilItEndsAsync(SurlServer server)
{
    Console.Write(await RunSessionAsync(server, "hello\r\nQUIT\r\n"));
    var echoExchangeEnded = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded, Scheme = "echo" };
    SurlEvent ended = await server.WaitForEventAsync(echoExchangeEnded, TimeSpan.FromSeconds(10), CancellationToken.None);
    return (ExchangeEndedEvent)ended;
}

// One client session: connect, optionally say nothing for a while, send text, read until the server closes.
static async Task<string> RunSessionAsync(SurlServer server, string text, TimeSpan silenceBeforeSending = default)
{
    using var client = new TcpClient();
    await client.ConnectAsync("127.0.0.1", server.BoundUrl.Port);
    NetworkStream stream = client.GetStream();
    await Task.Delay(silenceBeforeSending);
    var received = new MemoryStream();
    try
    {
        await stream.WriteAsync(Encoding.ASCII.GetBytes(text));
        await stream.CopyToAsync(received);
    }
    catch (IOException)
    {
        // A dropped connection is reset; what came before it is kept.
    }

    return Encoding.ASCII.GetString(received.ToArray());
}

static string DescribeReply(string reply)
{
    bool isNothingBack = reply == "";
    return isNothingBack ? "nothing back" : reply;
}

static string ShowLineEndings(byte[] bytes)
{
    string text = Encoding.ASCII.GetString(bytes);
    return text
        .Replace("\r", "\\r")
        .Replace("\n", "\\n");
}

// The in-house protocol: each line comes back as sent; QUIT is answered BYE and ends the session; a
// line longer than the server's line limit is answered ERR line too long and ends it.
sealed class EchoServer : IConnectionProtocolServer
{
    public IReadOnlyList<string> Schemes => ["echo"];

    public async Task ServeAsync(IConnection connection, ExchangeContext context)
    {
        var lineSoFar = new List<byte>();
        var buffer = new byte[4096];
        int bytesRead;
        while ((bytesRead = await connection.ReadAsync(buffer, context.CancellationToken)) > 0)
        {
            bool isSessionOver = await AnswerEachCompleteLineAsync(buffer[..bytesRead], lineSoFar, connection, context);
            if (isSessionOver)
            {
                return;
            }
        }
    }

    // A line is kept across reads until its line ending arrives. Returns true once the session is over.
    static async Task<bool> AnswerEachCompleteLineAsync(byte[] bytes, List<byte> lineSoFar, IConnection connection, ExchangeContext context)
    {
        foreach (byte nextByte in bytes)
        {
            lineSoFar.Add(nextByte);
            bool isLineTooLong = lineSoFar.Count > context.Limits.MaxLineBytes;
            if (isLineTooLong)
            {
                await SendLineAsync("ERR line too long", connection, context);
                return true;
            }

            bool isLineComplete = nextByte == (byte)'\n';
            if (!isLineComplete)
            {
                continue;
            }

            string line = Encoding.ASCII.GetString(lineSoFar.ToArray()).TrimEnd('\r', '\n');
            lineSoFar.Clear();
            if (line == "QUIT")
            {
                await SendLineAsync("BYE", connection, context);
                return true;
            }

            await SendLineAsync(line, connection, context);
        }

        return false;
    }

    static async Task SendLineAsync(string text, IConnection connection, ExchangeContext context)
    {
        byte[] lineWithEnding = Encoding.ASCII.GetBytes(text + "\r\n");
        await connection.WriteAsync(lineWithEnding, context.CancellationToken);
    }
}
