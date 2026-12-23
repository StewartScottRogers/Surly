// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Reads a server-streaming gRPC method with Curl.Api against a Surl.Api server in one process.
// Run: dotnet run read-a-stream.cs -- MODE
//   stream      Expand with a count of 3, each reply as JSON
//   empty       a count of 0, and no count
//   limit       a count above 1000
//   arrival     each reply held back 300 ms, read for one second
//   part-way    a stream that ends in a status after its replies
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string mode = args.Length > 0 ? args[0] : "stream";

// The server, in-process: port 0 takes a free one. surl.test.Echo is built in, with Expand, a server stream.
await using SurlServer server = await SurlServer.StartAsync(new SurlServerOptions
{
    ListenUrls = { "grpc://127.0.0.1:0" },
    AllowAnonymous = true,
});
await using CurlClient client = CurlClient.Create();
string expandMethodUrl = $"{server.BoundUrl}surl.test.Echo/Expand";

// The first Curl.Api request in a process pays a one-time set-up of about four seconds; make it before any timing.
await CallExpandAsync("""{"message":"warm-up"}""", CancellationToken.None);

switch (mode)
{
    case "stream":
        string replies = await CallExpandAsync("""{"message":"s","count":3}""", CancellationToken.None);
        Console.WriteLine(OnOneLine(replies));
        break;
    case "empty":
        Console.WriteLine($"count 0: [{await CallExpandAsync("""{"message":"s","count":0}""", CancellationToken.None)}]");
        Console.WriteLine($"no count: [{await CallExpandAsync("""{"message":"s"}""", CancellationToken.None)}]");
        break;
    case "limit":
        await PrintTheCallOrItsFailureAsync("""{"message":"s","count":1001}""");
        break;
    case "part-way":
        await PrintTheCallOrItsFailureAsync("""{"message":"s","count":3,"statusCode":13,"statusMessage":"boom"}""");
        break;
    case "arrival":
        await ReadForOneSecondAsync();
        break;
    default:
        Console.Error.WriteLine($"unknown mode {mode}");
        return 2;
}

return 0;

CurlRequest ExpandRequest(string json) =>
    new(HttpMethod.Post, expandMethodUrl) { Body = Encoding.UTF8.GetBytes(json) };

// One call: the replies are the response body, a JSON object each.
async Task<string> CallExpandAsync(string json, CancellationToken cancellation)
{
    CurlResponse response = await client.SendAsync(ExpandRequest(json), cancellation);
    await using Stream body = response.Body;
    using var reader = new StreamReader(body);
    string replies = await reader.ReadToEndAsync(cancellation);
    return replies.TrimEnd();
}

async Task PrintTheCallOrItsFailureAsync(string json)
{
    try
    {
        Console.WriteLine(await CallExpandAsync(json, CancellationToken.None));
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{failure.Code} ({(int)failure.Code}): {failure.Message}");
    }
}

async Task ReadForOneSecondAsync()
{
    using var oneSecond = new CancellationTokenSource(TimeSpan.FromSeconds(1));
    var received = new StringBuilder();
    try
    {
        CurlRequest request = ExpandRequest("""{"message":"s","count":10,"delayMilliseconds":300}""");
        CurlResponse response = await client.SendAsync(request, oneSecond.Token);
        await using Stream body = response.Body;
        await ReadUntilTheEndAsync(body, received, oneSecond.Token);
        Console.WriteLine("stream ended");
    }
    catch (OperationCanceledException)
    {
        int replyCount = received.ToString().Split("\"message\"").Length - 1;
        bool wasCutPartWay = replyCount is > 0 and < 10;
        string replyCountShown = wasCutPartWay ? "some" : replyCount.ToString();
        Console.WriteLine($"cancelled with {replyCountShown} of 10 replies");
    }
}

// The text is gathered as it arrives, so what came before a cancellation is still there to count.
static async Task ReadUntilTheEndAsync(Stream body, StringBuilder received, CancellationToken cancellation)
{
    var buffer = new byte[4096];
    while (true)
    {
        int bytesRead = await body.ReadAsync(buffer, cancellation);
        if (bytesRead == 0)
        {
            return;
        }

        received.Append(Encoding.UTF8.GetString(buffer, 0, bytesRead));
    }
}

static string OnOneLine(string text)
{
    IEnumerable<string> trimmedLines = text
        .Split('\n')
        .Select(line => line.Trim());
    return string.Join(" ", trimmedLines);
}
