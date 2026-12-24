// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# test that tells a clean close from a reset: Surl.Api serves a 2,000,000-byte file and cuts the
// connection once it has sent 1,000,000 bytes, closing it cleanly or resetting it; Curl.Api downloads
// it, and the program says how the download ended, what arrived, and what the server recorded.
// Run: dotnet run program.cs -- <case>
//   graceful  the cut closes the connection cleanly (the default)
//   reset     the cut resets the connection
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Output;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "graceful";
FaultClose close = scenario == "reset" ? FaultClose.Reset : FaultClose.Graceful;

// big.bin: 2,000,000 random bytes. One rule cuts every connection once 1,000,000 bytes, the response head
// included, have gone out on it. The verbose log goes to a StringWriter; the exchanges are recorded.
byte[] bigFile = RandomNumberGenerator.GetBytes(2_000_000);
var log = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    Faults = { SurlFault.DropConnection() with { AfterBytes = 1_000_000, Close = close } },
    RecordExchanges = true,
    Log = log,
    LogLevel = LogLevel.Verbose,
};
options.Files["big.bin"] = bigFile;
await using SurlServer server = await SurlServer.StartAsync(options);

// The timeout bounds the whole transfer, the body included, so a cut that never reaches the client
// still ends as a CurlException.
await using CurlClient client = CurlClient.Create(new CurlClientOptions { Timeout = TimeSpan.FromSeconds(30) });
var kept = new MemoryStream();
await DownloadAsync();
ReportWhatWasSentAndReceived();
ReportTheServersAccount();
return 0;

async Task DownloadAsync()
{
    int status = 0;
    try
    {
        CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}big.bin"), CancellationToken.None);
        status = response.StatusCode;
        await using Stream body = response.Body;
        await body.CopyToAsync(kept);
        Console.WriteLine($"{scenario}: {status}, {kept.Length} bytes, complete");
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{scenario}: {status}, {kept.Length} bytes, then CurlException {(int)failure.Code} {failure.Code}: {failure.Message}");
    }
}

// What the server sent: the recorded exchange's bytes, the response head and then the body.
void ReportWhatWasSentAndReceived()
{
    byte[] sent = server.Exchanges.Single().Sent;
    int headLength = sent.AsSpan().IndexOf("\r\n\r\n"u8) + 4;
    int sentBodyLength = sent.Length - headLength;
    bool isStartOfFile = kept.ToArray().AsSpan().SequenceEqual(bigFile.AsSpan(0, (int)kept.Length));
    Console.WriteLine($"sent {sent.Length} bytes: a {headLength}-byte head and {sentBodyLength} body bytes");
    Console.WriteLine($"received: {kept.Length} of the {sentBodyLength} body bytes sent, the start of the file: {isStartOfFile}");
}

// The server's own account: the event, then the log line about the cut.
void ReportTheServersAccount()
{
    IEnumerable<FaultAppliedEvent> appliedFaults = server
        .FindEvents(new SurlEventQuery { Kind = SurlEventKind.FaultApplied })
        .OfType<FaultAppliedEvent>();
    foreach (FaultAppliedEvent applied in appliedFaults)
    {
        Console.WriteLine($"event: rule {applied.RuleId}, {applied.Kind}");
    }

    string cutLine = log.ToString()
        .Split('\n')
        .Single(line => line.Contains("bytes sent by fault rule"))
        .TrimEnd();
    string whatHappened = Regex.Match(cutLine, @"Exchange \d+ (.*)").Groups[1].Value;
    Console.WriteLine($"log: {whatHappened}");
}
