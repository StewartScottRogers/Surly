// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Updates an old copy of notes.txt to the version surl serves, by zsync through Curl.Api, and counts
// the bytes the server sent: the request it received, the bytes of the body it answered with.
// Run: dotnet run program.cs [-- <scenario>]
//   changed        the old copy differs in block 3 only (the default)
//   up-to-date     the seed already holds every block
//   no-seed        the seed is not there, so every block is missing
//   other-version  the URL serves a version the control file does not describe
//   not-control    the control file is not a control file
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "changed";

// 64 bytes in four blocks of 16. The old copy differs from the new version in block 3 only, and
// notes-v3.txt is a third version the control file does not describe.
const string NewVersion = "block 1 is same\nblock 2 is same\nblock 3 changed\nblock 4 is same\n";
const string OldVersion = "block 1 is same\nblock 2 is same\nblock 3 was old\nblock 4 is same\n";
const string ThirdVersion = "block 1 is same\nblock 2 is same\nblock 3 redone.\nblock 4 is same\n";

// The control file zsyncmake would write for the new version: a header, an empty line, then for
// each block 2 bytes of the rolling checksum and 4 of MD4, as Hash-Lengths: 1,2,4 says.
const string Header =
    "zsync: 0.6.2\nFilename: notes.txt\nBlocksize: 16\nLength: 64\nHash-Lengths: 1,2,4\n" +
    "SHA-1: e7aeb7794262ecb221007c8152c2c6cb02426378\n\n";
byte[] blockChecksums =
[
    0x2E, 0x06, 0x9E, 0x12, 0xCA, 0xAB,
    0x2E, 0x10, 0x5D, 0xC2, 0x41, 0xE9,
    0x2F, 0x08, 0x65, 0x9B, 0xFC, 0xC9,
    0x2E, 0x24, 0xEA, 0xC5, 0x65, 0xB5,
];
File.WriteAllBytes("notes.txt.zsync", [.. Encoding.ASCII.GetBytes(Header), .. blockChecksums]);
File.WriteAllText("notes.txt", OldVersion);
File.WriteAllText("current.txt", NewVersion);

var serverOptions = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, RecordExchanges = true };
serverOptions.Files["notes.txt"] = Encoding.ASCII.GetBytes(NewVersion);
serverOptions.Files["notes-v3.txt"] = Encoding.ASCII.GetBytes(ThirdVersion);
await using SurlServer server = await SurlServer.StartAsync(serverOptions);

// zsync and zsync-seed are curl's --zsync and --zsync-seed, named as curl --extended-help names them.
string controlFile = scenario == "not-control" ? "notes.txt" : "notes.txt.zsync";
List<KeyValuePair<string, string?>> options = [new("zsync", controlFile)];
switch (scenario)
{
    case "up-to-date":
        options.Add(new("zsync-seed", "current.txt"));
        break;
    case "no-seed":
        options.Add(new("zsync-seed", "absent.txt"));
        break;
}

string file = scenario == "other-version" ? "notes-v3.txt" : "notes.txt";
var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{file}") { ExtensionOptions = [.. options] };

try
{
    await using CurlClient client = CurlClient.Create();
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    using var joined = new MemoryStream();
    await using (Stream body = response.Body)
    {
        await body.CopyToAsync(joined);
    }

    string text = Encoding.ASCII.GetString(joined.ToArray());
    Console.WriteLine($"status {response.StatusCode}, {joined.Length} bytes");
    Console.WriteLine($"identical to the server's notes.txt: {text == NewVersion}");
}
catch (CurlException failure)
{
    Console.WriteLine($"{failure.Code}: {failure.Message}");
}

// What crossed the network: each request the server received, and, when it answered one request,
// the bytes of that answer's body. (A second request on the same connection shares the record.)
List<string> requestLines = server.Exchanges
    .Select(exchange => Encoding.ASCII.GetString(exchange.Received.ToArray()))
    .SelectMany(received => received.Split("\r\n"))
    .Where(line => line.StartsWith("GET ") || line.StartsWith("Range: "))
    .ToList();
int requestCount = requestLines.Count(line => line.StartsWith("GET "));
Console.WriteLine($"requests received: {requestCount}");
requestLines.ForEach(line => Console.WriteLine($"  {line}"));
if (requestCount == 1)
{
    byte[] sent = server.Exchanges[0].Sent.ToArray();
    int bodyStart = IndexOfBlankLine(sent) + 4;
    Console.WriteLine($"body bytes sent: {sent.Length - bodyStart}");
}

SurlExitCode stopCode = await server.StopAsync();
Console.WriteLine($"stopped: {stopCode}");
return 0;

static int IndexOfBlankLine(byte[] sent)
{
    ReadOnlySpan<byte> blankLine = "\r\n\r\n"u8;
    return sent.AsSpan().IndexOf(blankLine);
}
