// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Replays a Kafka topic from an offset with Surl.Api and Curl.Api, in one process.
// Run: dotnet run program.cs
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

// The broker, in-process. AllowAnonymous is --allow-anonymous: no login, for a test.
await using SurlServer server = await StartBrokerAsync();
await using CurlClient client = CurlClient.Create();

// The consumer has read the records at offsets 0 to 2 and saved the offset 3.
foreach (string value in new[] { "a", "b", "c" })
{
    await ProduceAsync(server, value);
}

await ProduceAsync(server, "d");
await ProduceAsync(server, "e");

await ConsumeAsync("saved offset 3", server, "3");
await ConsumeAsync("no offset", server, null);
await ConsumeAsync("offset 0", server, "0");
await ConsumeAsync("offset 2", server, "2");
await ConsumeAsync("caught up at 5", server, "5");
await ProduceAsync(server, "f");
await ConsumeAsync("resume at 5", server, "5");
await ConsumeAsync("past the end at 7", server, "7");
await ConsumeAsync("not a number", server, "abc");

await PrintLogFromTheServerSideAsync();

// A new server has a new, empty log, so the saved offset 6 is past its end.
await using SurlServer restarted = await StartBrokerAsync();
await ConsumeAsync("after a restart at 6", restarted, "6");
return 0;

// The server side sees offsets, which curl never prints.
async Task PrintLogFromTheServerSideAsync()
{
    SurlLogPage page = await server.Messages.ReadLogAsync("orders", fromOffset: 4, cancellationToken: CancellationToken.None);
    IEnumerable<string> records = page.Records
        .Select(record => $"{record.Offset}={Encoding.UTF8.GetString(record.Payload.Span)}");
    Console.WriteLine($"log from 4: {string.Join(" ", records)}, next {page.NextOffset}");

    try
    {
        await server.Messages.ReadLogAsync("orders", fromOffset: 7, cancellationToken: CancellationToken.None);
    }
    catch (SurlReadRefusedException)
    {
        Console.WriteLine("log from 7: SurlReadRefusedException");
    }
}

static Task<SurlServer> StartBrokerAsync() =>
    SurlServer.StartAsync(new SurlServerOptions { ListenUrls = { "kafka://127.0.0.1:0" }, AllowAnonymous = true });

// The server is given its records directly: PublishAsync appends to the topic, as a producer would.
static Task ProduceAsync(SurlServer broker, string value) =>
    broker.Messages.PublishAsync("orders", Encoding.UTF8.GetBytes(value));

// A GET is a consume from the offset in the query, or from 0 without one, to the end of the log.
async Task ConsumeAsync(string label, SurlServer broker, string? offset)
{
    string query = offset is null ? "" : $"?offset={offset}";
    try
    {
        var consumeRequest = new CurlRequest(HttpMethod.Get, $"{broker.BoundUrl}orders{query}");
        CurlResponse response = await client.SendAsync(consumeRequest, CancellationToken.None);
        await using Stream body = response.Body;
        string consumedText = await new StreamReader(body).ReadToEndAsync();
        string[] values = consumedText.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Console.WriteLine($"{label}: [{string.Join(", ", values)}]");
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{label}: CurlException {(int)failure.Code} {failure.Code}: {failure.Message}");
    }
}
