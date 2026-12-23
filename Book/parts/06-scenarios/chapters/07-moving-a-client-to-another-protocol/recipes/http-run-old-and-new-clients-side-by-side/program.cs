// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// The old client (HttpClient) and the new one (Curl.Api) make the same two calls, each against its
// own in-process Surl.Api server, and the test compares what the servers recorded.
// Run: dotnet run program.cs [-- <case>]
//   (none)    compare the two records, request by request (the default)
//   headers   the header names each client sent
//   aligned   the old client told to send what the new one does by default
//   stored    what each server holds after the upload
//   refused   the same run against servers that allow no anonymous upload
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "compare";
bool shouldAllowAnonymousUploads = scenario != "refused";
bool shouldAlignOldClient = scenario == "aligned";

// Two servers with the same options, one for each client, so each record holds one client's calls and no other.
await using SurlServer oldServer = await SurlServer.StartAsync(CreateServerOptions());
await using SurlServer newServer = await SurlServer.StartAsync(CreateServerOptions());

int oldClientPutStatus = await RunOldClientAsync();
int newClientPutStatus = await RunNewClientAsync();

// Both clients are disposed, so their connections are closed: wait, bounded, for each server to record the end.
var exchangeEnded = new SurlEventQuery { Scheme = "http", Kind = SurlEventKind.ExchangeEnded };
await oldServer.WaitForEventAsync(exchangeEnded, TimeSpan.FromSeconds(30));
await newServer.WaitForEventAsync(exchangeEnded, TimeSpan.FromSeconds(30));
List<RecordedRequest> oldClientRequests = ReadRecordedRequests(oldServer);
List<RecordedRequest> newClientRequests = ReadRecordedRequests(newServer);

switch (scenario)
{
    case "compare":
    case "aligned":
        CompareRequestByRequest();
        break;

    case "headers":
        Console.WriteLine($"old, PUT: {string.Join(", ", HeaderNames(oldClientRequests[1]))}");
        Console.WriteLine($"new, PUT: {string.Join(", ", HeaderNames(newClientRequests[1]))}");
        break;

    case "refused":
        Console.WriteLine($"PUT answered {oldClientPutStatus} to the old client and {newClientPutStatus} to the new one");
        Console.WriteLine($"requests recorded: {oldClientRequests.Count} and {newClientRequests.Count}");
        break;

    case "stored":
        SurlFileContents storedByOldClient = await oldServer.Files.ReadAsync("/up.txt");
        SurlFileContents storedByNewClient = await newServer.Files.ReadAsync("/up.txt");
        Console.WriteLine($"old server holds: {Encoding.UTF8.GetString(storedByOldClient.Bytes.Span)} ({storedByOldClient.ByteCount} bytes)");
        Console.WriteLine($"new server holds: {Encoding.UTF8.GetString(storedByNewClient.Bytes.Span)} ({storedByNewClient.ByteCount} bytes)");
        break;
}
return 0;

SurlServerOptions CreateServerOptions()
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "http://127.0.0.1:0" },
        RecordExchanges = true,
        AllowUploads = true,
        AllowAnonymous = shouldAllowAnonymousUploads,
    };
    options.Files["report.txt"] = "totals\n"u8.ToArray();
    return options;
}

// The old client: a GET, then a PUT with a header of its own. Its answer to the PUT is the status.
async Task<int> RunOldClientAsync()
{
    using var oldClient = new HttpClient();
    if (shouldAlignOldClient)
    {
        oldClient.DefaultRequestHeaders.Add("Accept", "*/*");
    }

    await oldClient.GetStringAsync($"{oldServer.BoundUrl}report.txt");
    var put = new HttpRequestMessage(HttpMethod.Put, $"{oldServer.BoundUrl}up.txt")
    {
        Content = new StringContent("hello", Encoding.UTF8, "text/plain"),
    };
    put.Headers.Add("X-Trace", "abc");
    HttpResponseMessage putResponse = await oldClient.SendAsync(put);
    return (int)putResponse.StatusCode;
}

// The new client: the same two calls.
async Task<int> RunNewClientAsync()
{
    await using CurlClient client = CurlClient.Create();
    CurlResponse getResponse = await client.SendAsync(new CurlRequest(HttpMethod.Get, $"{newServer.BoundUrl}report.txt"), CancellationToken.None);
    await DrainBodyAsync(getResponse);

    var put = new CurlRequest(HttpMethod.Put, $"{newServer.BoundUrl}up.txt")
    {
        Body = "hello"u8.ToArray(),
        Headers = [new("X-Trace", "abc"), new("Content-Type", "text/plain; charset=utf-8")],
    };
    CurlResponse putResponse = await client.SendAsync(put, CancellationToken.None);
    int putStatus = putResponse.StatusCode;
    await DrainBodyAsync(putResponse);
    return putStatus;
}

static async Task DrainBodyAsync(CurlResponse response)
{
    await using Stream body = response.Body;
    await body.CopyToAsync(Stream.Null);
}

void CompareRequestByRequest()
{
    Console.WriteLine($"requests recorded: {oldClientRequests.Count} and {newClientRequests.Count}");
    for (int index = 0; index < oldClientRequests.Count; index++)
    {
        RecordedRequest oldRequest = oldClientRequests[index];
        RecordedRequest newRequest = newClientRequests[index];
        bool isSameLine = oldRequest.Line == newRequest.Line;
        bool isSameBody = oldRequest.Body == newRequest.Body;
        string onlyInOld = string.Join(", ", oldRequest.Headers.Except(newRequest.Headers));
        string onlyInNew = string.Join(", ", newRequest.Headers.Except(oldRequest.Headers));
        Console.WriteLine($"{oldRequest.Line}: same line {isSameLine}, same body {isSameBody}, " +
            $"headers only in the old: [{onlyInOld}], only in the new: [{onlyInNew}]");
    }
}

static IEnumerable<string> HeaderNames(RecordedRequest request) =>
    request.Headers.Select(header => header.Split(':')[0]);

// The requests a server recorded, in order: the request line, the headers (the host's port left out) and the body.
static List<RecordedRequest> ReadRecordedRequests(SurlServer server)
{
    IEnumerable<string> receivedTexts = server.Exchanges
        .OrderBy(exchange => exchange.ExchangeId)
        .Select(exchange => Encoding.UTF8.GetString(exchange.Received));
    string unread = string.Concat(receivedTexts);

    var requests = new List<RecordedRequest>();
    while (unread.Length > 0)
    {
        int headEnd = unread.IndexOf("\r\n\r\n", StringComparison.Ordinal);
        string[] headLines = unread[..headEnd].Split("\r\n");
        string[] headerLines = headLines[1..];
        int bodyLength = ReadContentLength(headerLines);
        int bodyStart = headEnd + 4;

        List<string> comparableHeaders = headerLines
            .Select(header => header.StartsWith("Host:") ? "Host: <server>" : header)
            .OrderBy(header => header, StringComparer.Ordinal)
            .ToList();
        requests.Add(new RecordedRequest(headLines[0], comparableHeaders, unread.Substring(bodyStart, bodyLength)));
        unread = unread[(bodyStart + bodyLength)..];
    }
    return requests;
}

static int ReadContentLength(string[] headerLines)
{
    string? contentLengthLine = headerLines.FirstOrDefault(header => header.StartsWith("Content-Length:"));
    if (contentLengthLine is null)
    {
        return 0;
    }

    return int.Parse(contentLengthLine.Split(':')[1].Trim());
}

record RecordedRequest(string Line, List<string> Headers, string Body);
