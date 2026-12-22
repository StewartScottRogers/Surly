// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Sends a request through Curl.Api with and without the client-hints extension option, and
// reads, from the request head Surl.Api recorded, which of the three hints arrived.
// Run: dotnet run program.cs [-- off]
//   (no argument) the request carries the extension option client-hints
//   off           the request carries no extension option
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Text;
using Curl.Api;
using Surl.Api;

bool shouldSendHints = args.Length == 0 || args[0] != "off";

// The server, in-process, on loopback over plain http; it records every byte it receives.
var serverOptions = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    RecordExchanges = true,
};
serverOptions.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(serverOptions);

// The client. Extension options are named as `curl --extended-help` names them; client-hints is a flag.
await using CurlClient client = CurlClient.Create();
var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}hello.txt")
{
    ExtensionOptions = shouldSendHints ? [new("client-hints", null)] : [],
};

CurlResponse response = await client.SendAsync(request, CancellationToken.None);
await using Stream body = response.Body;
string answer = await new StreamReader(body).ReadToEndAsync();
Console.WriteLine($"answer: {response.StatusCode} {answer.TrimEnd()}");

foreach (string line in ReadRequestHeadFromServerRecord().Where(line => line.StartsWith("Sec-CH-", StringComparison.OrdinalIgnoreCase)))
{
    Console.WriteLine($"arrived: {line}");
}

Console.WriteLine("done");
return 0;

// The bytes the server received, in order, up to the blank line that ends the request head.
IEnumerable<string> ReadRequestHeadFromServerRecord()
{
    string received = string.Concat(server.Exchanges
        .SelectMany(exchange => exchange.Chunks)
        .Where(chunk => chunk.Direction == SurlExchangeDirection.Received)
        .Select(chunk => Encoding.ASCII.GetString(chunk.Bytes.Span)));
    string head = received.Split("\r\n\r\n")[0];
    return head.Split("\r\n");
}
