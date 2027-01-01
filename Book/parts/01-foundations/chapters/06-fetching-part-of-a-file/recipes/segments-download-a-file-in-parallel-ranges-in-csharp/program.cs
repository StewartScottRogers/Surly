// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Downloads a large file through Curl.Api in segments and checks the joined bytes against the original.
// Run: dotnet run program.cs -- <case>
//   four       four segments of the file (the default)
//   one        one segment, an ordinary download
//   own-range  segments together with a Range header of the request's own
//   missing    four segments of a file the server does not have
//   zero       a count of 0
//   sixty-five a count of 65
#:package Surly.Surl.Api@1.0.1
#:package Surly.Curl.Api@1.0.3

using System.Security.Cryptography;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "four";

// The original: 40000 bytes that repeat every 251, so no two segments hold the same bytes.
byte[] original = Enumerable
    .Range(0, 40_000)
    .Select(position => (byte)(position % 251))
    .ToArray();
// RecordExchanges keeps what the server was sent, to show what curl asked for.
var serverOptions = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, RecordExchanges = true };
serverOptions.Files["big.bin"] = original;
await using SurlServer server = await SurlServer.StartAsync(serverOptions);

string segmentCount = scenario switch
{
    "one" => "1",
    "zero" => "0",
    "sixty-five" => "65",
    _ => "4",
};
string file = scenario == "missing" ? "missing.bin" : "big.bin";
var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{file}")
{
    // segments is curl's --segments, named as curl --extended-help names it.
    ExtensionOptions = [new("segments", segmentCount)],
};
if (scenario == "own-range")
{
    request = request with { Headers = [new("Range", "bytes=0-99")] };
}

try
{
    await using CurlClient client = CurlClient.Create();
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    string? contentRange = response.Headers
        .FirstOrDefault(header => header.Key.Equals("Content-Range", StringComparison.OrdinalIgnoreCase))
        .Value;
    await using Stream body = response.Body;
    using var joined = new MemoryStream();
    await body.CopyToAsync(joined);
    byte[] downloaded = joined.ToArray();

    Console.WriteLine(response.StatusCode);
    if (contentRange is not null)
    {
        Console.WriteLine($"Content-Range: {contentRange}");
    }
    Console.WriteLine($"{downloaded.Length} bytes");
    bool isTheOriginal = SHA256.HashData(downloaded).AsSpan().SequenceEqual(SHA256.HashData(original));
    Console.WriteLine($"identical to the original: {isTheOriginal && downloaded.SequenceEqual(original)}");

    // The record can trail the client by a moment; four segments are a one-byte probe and four ranges.
    int expectedRanges = scenario == "four" ? 5 : 0;
    var waited = System.Diagnostics.Stopwatch.StartNew();
    while (RangeHeaders().Length < expectedRanges && waited.Elapsed.TotalSeconds < 10)
    {
        await Task.Delay(100);
    }

    if (scenario == "four")
    {
        Console.WriteLine($"asked for: {string.Join(", ", RangeHeaders())}");
    }
}
catch (CurlException failure)
{
    Console.WriteLine($"{failure.Code}: {failure.Message}");
    Console.WriteLine($"connections the server saw: {server.Exchanges.Count()}");
}
finally
{
    SurlExitCode stopCode = await server.StopAsync();
    Console.WriteLine($"stopped: {stopCode}");
}

return 0;

// The Range headers the server received, lowest first byte first.
string[] RangeHeaders() => server.Exchanges
    .SelectMany(exchange => System.Text.Encoding.ASCII.GetString(exchange.Received).Split("\r\n"))
    .Where(line => line.StartsWith("Range: "))
    .Select(line => line["Range: ".Length..])
    .OrderBy(range => long.Parse(range["bytes=".Length..range.IndexOf('-')]))
    .ThenBy(range => range.Length)
    .ToArray();
