// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Hosts surl's TELNET server with Surl.Api and holds a line session with it through Curl.Api.
// Run: dotnet run telnet-session.cs [-- case]
//   session    send hello, world and quit, and print the echo (the default)
//   upper      end the session with QUIT in capitals
//   no-quit    send one line and read until the server has gone quiet
//   too-long   send a line of 9000 characters
//   banner     read the banner and the terminal type the client announces
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Surl.Api;
using Surl.Output;

string scenario = args.Length > 0 ? args[0] : "session";
bool isBannerOnly = scenario == "banner";

var serverLog = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "telnet://127.0.0.1:0" },
    Log = serverLog,
    LogLevel = LogLevel.Verbose,
};
await using SurlServer server = await SurlServer.StartAsync(options);
await using CurlClient client = CurlClient.Create();

string[] linesToSend = ChooseLinesToSend(scenario);
CurlRequest request = CreateSessionRequest(server.BoundUrl, linesToSend);

// SendAsync returns once the session is open; the response body is what the server sends.
CurlResponse response = await client.SendAsync(request, CancellationToken.None);
await using Stream body = response.Body;
SessionTranscript transcript = await ReadSessionAsync(body, shouldStopAfterFirstLine: isBannerOnly);

if (isBannerOnly)
{
    await PrintBannerAndTerminalTypeAsync(transcript.Text, serverLog);
    return 0;
}

Console.Write(transcript.Text.Replace("\r\n", "\n"));
Console.WriteLine($"[{transcript.EndState}]");
return 0;

static string[] ChooseLinesToSend(string scenario) => scenario switch
{
    "upper" => ["one", "QUIT", "never read"],
    "no-quit" => ["hello"],
    "too-long" => [new string('a', 9000), "never read"],
    "banner" => [],
    _ => ["hello", "world", "quit"],
};

// The lines to send, as the body of the request: Curl.Api sends a body to a Telnet server as curl -T does.
static CurlRequest CreateSessionRequest(Uri serverUrl, string[] linesToSend)
{
    string sessionText = string.Concat(linesToSend.Select(line => line + "\r\n"));
    return new CurlRequest(HttpMethod.Put, serverUrl.ToString())
    {
        Body = Encoding.ASCII.GetBytes(sessionText),
        Telnet = new CurlTelnetOptions { TelnetOptions = ["TTYPE=vt100"] },
    };
}

static async Task<SessionTranscript> ReadSessionAsync(Stream body, bool shouldStopAfterFirstLine)
{
    var receivedText = new StringBuilder();
    byte[] buffer = new byte[1024];
    while (true)
    {
        // Read until the server closes, or until it has said nothing for five seconds: long enough
        // for a close to arrive on a loaded machine, short enough to end a session that stays open.
        using var quietTimer = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        try
        {
            int bytesRead = await body.ReadAsync(buffer, quietTimer.Token);
            if (bytesRead == 0)
            {
                return new SessionTranscript(receivedText.ToString(), "the server closed the connection");
            }

            receivedText.Append(Encoding.ASCII.GetString(buffer, 0, bytesRead));
            bool hasFirstLineArrived = receivedText.ToString().Contains('\n');
            if (shouldStopAfterFirstLine && hasFirstLineArrived)
            {
                return new SessionTranscript(receivedText.ToString(), "the banner has arrived");
            }
        }
        catch (OperationCanceledException)
        {
            return new SessionTranscript(receivedText.ToString(), "the server went quiet and the session is still open");
        }
    }
}

// The first line only; the server's verbose log names the terminal type the client announced.
static async Task PrintBannerAndTerminalTypeAsync(string receivedText, StringWriter serverLog)
{
    Console.WriteLine(receivedText.Split("\r\n")[0]);
    await Task.Delay(500);

    IEnumerable<string> terminalTypeLines = serverLog
        .ToString()
        .Split('\n')
        .Where(line => line.Contains("terminal type"));
    foreach (string logLine in terminalTypeLines)
    {
        string message = logLine[(logLine.IndexOf('*') + 2)..];
        Console.WriteLine(message.TrimEnd());
    }
}

record SessionTranscript(string Text, string EndState);
