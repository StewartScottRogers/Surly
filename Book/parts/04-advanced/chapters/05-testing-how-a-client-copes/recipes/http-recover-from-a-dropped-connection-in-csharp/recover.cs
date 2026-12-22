// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Serves a file with Surl.Api, dropping the first request for it, and fetches it with Curl.Api,
// retrying once on a failure. Run: dotnet run recover.cs -- [retries] [file]
//   retries   how many retries the client may make (1 if not given; 0 for none)
//   file      the file the client fetches: hello.txt (if not given) or other.txt
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using Curl.Api;
using Curl.Api.Codes;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

int allowedRetries = args.Length > 0 ? int.Parse(args[0]) : 1;
string wantedFile = args.Length > 1 ? args[1] : "hello.txt";

// The server: two files in memory, a rule that drops the first request for hello.txt once it
// has arrived, and a record of every exchange and event, so the program can count them afterwards.
var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, RecordExchanges = true };
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
options.Files["other.txt"] = "left alone\n"u8.ToArray();
options.Faults.Add(SurlFault.DropConnection() with { Stage = FaultStage.Command, Path = "/hello.txt", Times = 1 });
await using SurlServer server = await SurlServer.StartAsync(options);

// The client: the first attempt, then up to `allowedRetries` retries, each after a failure.
await using CurlClient client = CurlClient.Create();
int retriesMade = 0;
CurlCode? lastFailure = null;
for (int attempt = 1; ; attempt++)
{
    lastFailure = await TryFetchAsync(attempt);
    bool hasArrived = lastFailure is null;
    bool hasRetriesLeft = retriesMade < allowedRetries;
    if (hasArrived || !hasRetriesLeft)
    {
        break;
    }

    retriesMade++;
}

// What each side counted: the client its retries, the server its exchanges and the rule's uses.
Console.WriteLine($"retries: {retriesMade}");
Console.WriteLine($"exchanges: {server.Exchanges.Count}");
int faultsApplied = server.FindEvents(new SurlEventQuery { Kind = SurlEventKind.FaultApplied }).Count;
Console.WriteLine($"fault applied: {faultsApplied}");
SurlFaultRule rule = server.Faults.List().Single();
Console.WriteLine($"{rule.Id} remaining: {rule.Remaining}");

// 0 once the file arrived; curl's own exit code for the last failure otherwise.
if (lastFailure is CurlCode failureCode)
{
    return (int)failureCode;
}

return 0;

// One attempt: the failure's code, or null once the file has arrived.
async Task<CurlCode?> TryFetchAsync(int attempt)
{
    try
    {
        var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{wantedFile}");
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string text = await new StreamReader(body).ReadToEndAsync();
        Console.Write($"attempt {attempt}: {response.StatusCode} {text}");
        return null;
    }
    catch (CurlException failure)
    {
        // A dropped connection is a CurlException, not a response.
        Console.WriteLine($"attempt {attempt}: CurlException {(int)failure.Code} ({failure.Code})");
        return failure.Code;
    }
}
