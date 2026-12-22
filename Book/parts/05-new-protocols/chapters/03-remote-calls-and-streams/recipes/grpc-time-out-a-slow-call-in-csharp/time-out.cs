// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Gives gRPC calls a time limit with Curl.Api against a Surl.Api server in one process, and makes one slow on purpose.
// Run: dotnet run time-out.cs -- MODE
//   gives-up        a call held back 3 s, a client limit of 1 s
//   within-limit    a call held back 200 ms under a limit of 10 s
//   how-long        how long the client waited
//   server-deadline a grpc-timeout header of 300m
//   stream-deadline a stream cut by a 1S grpc-timeout
//   header          whether the limit goes to the server as grpc-timeout
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Diagnostics;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Output;

string mode = args.Length > 0 ? args[0] : "gives-up";

// The server, in-process: port 0 takes a free one. Its verbose log names the metadata of each call.
var serverLog = new StringWriter();
await using SurlServer server = await SurlServer.StartAsync(new SurlServerOptions
{
    ListenUrls = { "grpc://127.0.0.1:0" },
    AllowAnonymous = true,
    Log = serverLog,
    LogLevel = LogLevel.Verbose,
});
string echoServiceUrl = $"{server.BoundUrl}surl.test.Echo/";

// Headers a request carries beside what Curl.Api adds, and the ones it must not send: RemovedHeaders is curl's
// -H "name:", and with it the client's limit stays on the client.
KeyValuePair<string, string>[] noExtraHeaders = [];
string slowEchoRequest = """{"message":"x","delayMilliseconds":3000}""";

// The first Curl.Api request in a process pays a one-time set-up of about four seconds; make it before any timing.
await using (CurlClient warmUpClient = CurlClient.Create())
{
    await CallAsync(warmUpClient, "Echo", """{"message":"warm-up"}""", noExtraHeaders);
}

switch (mode)
{
    case "gives-up":
        await PrintTheAttemptAsync(1, "Echo", slowEchoRequest, noExtraHeaders, shouldRemoveTheTimeoutHeader: true);
        break;
    case "within-limit":
        await PrintTheAttemptAsync(10, "Echo", """{"message":"x","delayMilliseconds":200}""", noExtraHeaders);
        break;
    case "how-long":
        await TimeTheWaitAsync();
        break;
    case "server-deadline":
        await PrintTheAttemptAsync(10, "Echo", slowEchoRequest, [new("grpc-timeout", "300m")]);
        break;
    case "stream-deadline":
        await PrintTheAttemptAsync(10, "Expand", """{"message":"s","count":10,"delayMilliseconds":300}""", [new("grpc-timeout", "1S")]);
        break;
    case "header":
        await CheckWhetherTheLimitReachesTheServerAsync();
        break;
    default:
        Console.Error.WriteLine($"unknown mode {mode}");
        return 2;
}

return 0;

// A client whose whole-call limit is the given seconds, as curl's -m.
static CurlClient ClientWithALimitOf(int seconds)
{
    var options = new CurlClientOptions { Timeout = TimeSpan.FromSeconds(seconds) };
    return CurlClient.Create(options);
}

async Task PrintTheAttemptAsync(int limitInSeconds, string method, string json, KeyValuePair<string, string>[] headers, bool shouldRemoveTheTimeoutHeader = false)
{
    await using CurlClient client = ClientWithALimitOf(limitInSeconds);
    Console.WriteLine(await AttemptAsync(client, method, json, headers, shouldRemoveTheTimeoutHeader));
}

async Task TimeTheWaitAsync()
{
    await using CurlClient client = ClientWithALimitOf(1);
    Stopwatch clock = Stopwatch.StartNew();
    await AttemptAsync(client, "Echo", slowEchoRequest, noExtraHeaders, shouldRemoveTheTimeoutHeader: true);
    double secondsWaited = clock.Elapsed.TotalSeconds;
    bool endedAtTheLimit = secondsWaited is >= 1 and < 3;
    if (endedAtTheLimit)
    {
        Console.WriteLine("waited between 1 and 3 s");
        return;
    }

    Console.WriteLine($"waited {secondsWaited:F1} s");
}

async Task CheckWhetherTheLimitReachesTheServerAsync()
{
    await using CurlClient client = ClientWithALimitOf(5);
    await CallAsync(client, "Echo", """{"message":"x"}""", noExtraHeaders);
    Console.WriteLine($"after a call with the limit: {CountLogLinesNamingGrpcTimeout()} lines name grpc-timeout");
    await CallAsync(client, "Echo", """{"message":"x"}""", noExtraHeaders, shouldRemoveTheTimeoutHeader: true);
    Console.WriteLine($"after a call with the header removed: {CountLogLinesNamingGrpcTimeout()} lines name grpc-timeout");
}

// The log lines that list grpc-timeout among a call's metadata.
int CountLogLinesNamingGrpcTimeout() =>
    serverLog
        .ToString()
        .Split('\n')
        .Count(line => line.Contains("metadata: grpc-timeout"));

// One call: a POST of the request as JSON, the reply read to the end.
async Task<string> CallAsync(CurlClient client, string method, string json, KeyValuePair<string, string>[] headers, bool shouldRemoveTheTimeoutHeader = false)
{
    string[] removedHeaders = shouldRemoveTheTimeoutHeader ? ["grpc-timeout"] : [];
    var request = new CurlRequest(HttpMethod.Post, echoServiceUrl + method)
    {
        Body = Encoding.UTF8.GetBytes(json),
        Headers = headers,
        RemovedHeaders = removedHeaders,
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    using var reader = new StreamReader(body);
    string reply = await reader.ReadToEndAsync();
    return reply.Trim();
}

// The same call, with what a failure looks like: the code and name curl would exit with, and its message.
async Task<string> AttemptAsync(CurlClient client, string method, string json, KeyValuePair<string, string>[] headers, bool shouldRemoveTheTimeoutHeader = false)
{
    try
    {
        return await CallAsync(client, method, json, headers, shouldRemoveTheTimeoutHeader);
    }
    catch (CurlException failure)
    {
        string firstLineOfTheMessage = failure.Message.Split('\n')[0];
        return $"{failure.Code} ({(int)failure.Code}): {firstLineOfTheMessage}";
    }
}
