// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Starts a Curl.Api client before a Surl.Api server and retries until the server is listening,
// a bounded number of times. Run: dotnet run wait-for-server.cs -- [tries] [start]
//   tries   how many attempts the client may make in all (10 if not given)
//   start   when the server starts: seconds after the first refused attempt (2 if not given),
//           0 for before the client, or never
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Net;
using System.Net.Sockets;
using Curl.Api;
using Curl.Api.Codes;
using Curl.Api.Errors;
using Surl.Api;

int maximumAttempts = args.Length > 0 ? int.Parse(args[0]) : 10;
string serverStartDelay = args.Length > 1 ? args[1] : "2";

// A port both sides agree on in advance, as a test fixture would: ask the system for a free one.
int port = FindFreePort();
string fileUrl = $"http://127.0.0.1:{port}/hello.txt";

// The server, on its own schedule: before the client, some seconds after the client's first
// attempt is refused, or never. Counting from the refusal, not from the program's start, keeps a
// slow first request (the curl engine starting on a busy machine) from finding the server up.
SurlServerOptions options = CreateServerOptions(port);
Task<SurlServer>? serverStarting = null;
if (serverStartDelay == "0")
{
    SurlServer startedFirst = await SurlServer.StartAsync(options);
    serverStarting = Task.FromResult(startedFirst);
}

// The client: up to maximumAttempts attempts, one second apart, retrying only a refused connection.
await using CurlClient client = CurlClient.Create();
CurlCode? lastFailure = null;
for (int attempt = 1; attempt <= maximumAttempts; attempt++)
{
    lastFailure = await TryFetchAsync(client, fileUrl, attempt);
    if (lastFailure is null)
    {
        break;
    }

    bool shouldStartServerNow = serverStarting is null && serverStartDelay != "never";
    if (shouldStartServerNow)
    {
        serverStarting = StartServerAfterDelayAsync(options, int.Parse(serverStartDelay));
    }

    bool hasAttemptsLeft = attempt < maximumAttempts;
    if (hasAttemptsLeft)
    {
        await Task.Delay(TimeSpan.FromSeconds(1));
    }
}

if (lastFailure is not null)
{
    Console.WriteLine($"gave up after {maximumAttempts} attempts");
}

// Stop the server, if it started, and say how it stopped.
if (serverStarting is not null)
{
    await using SurlServer server = await serverStarting;
    Console.WriteLine($"server stopped: {await server.StopAsync()}");
}

// 0 once the file arrived; 7, curl's code for a refused connection, otherwise.
return lastFailure is null ? 0 : (int)lastFailure.Value;

// A port the system has just handed out and nothing holds.
static int FindFreePort()
{
    var probe = new TcpListener(IPAddress.Loopback, 0);
    probe.Start();
    int port = ((IPEndPoint)probe.LocalEndpoint).Port;
    probe.Stop();
    return port;
}

static SurlServerOptions CreateServerOptions(int port)
{
    var options = new SurlServerOptions { ListenUrls = { $"http://127.0.0.1:{port}" } };
    options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
    return options;
}

static async Task<SurlServer> StartServerAfterDelayAsync(SurlServerOptions options, int delayInSeconds)
{
    await Task.Delay(TimeSpan.FromSeconds(delayInSeconds));
    return await SurlServer.StartAsync(options);
}

// One attempt: null when the file arrived, CouldntConnect when nothing listened yet.
static async Task<CurlCode?> TryFetchAsync(CurlClient client, string fileUrl, int attempt)
{
    try
    {
        CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, fileUrl), CancellationToken.None);
        await using Stream body = response.Body;
        string content = await new StreamReader(body).ReadToEndAsync();
        Console.Write($"attempt {attempt}: {response.StatusCode} {response.ReasonPhrase}, {content}");
        return null;
    }
    catch (CurlException refused) when (refused.Code == CurlCode.CouldntConnect)
    {
        // Nothing listening yet: curl's exit code 7. Any other failure is not this program's to retry.
        Console.WriteLine($"attempt {attempt}: CurlException {(int)refused.Code} ({refused.Code})");
        return refused.Code;
    }
}
