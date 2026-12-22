// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test reads a Kafka topic's log after the code under test has run: the service produces order events, and the
// test reads the broker's own log with Surl.Api and checks each record's offset, key and value against what it
// expects. Reading takes nothing from the log.
// Run: dotnet run check-log.cs -- <scenario>
//   solution      four events produced, the log read and compared
//   fields        each record's key and timestamp
//   pages         the log read two records at a time
//   kept          the log read twice, and consumed with Curl.Api afterwards
//   dropped       the service skips an event; the test fails and names it
//   wrong-value   the service writes the wrong status; the test fails and names the offset
//   past-the-end  a read from an offset past the end
//   no-topic      a read of a topic nobody wrote to
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Text;
using Curl.Api;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "solution";

// The broker, in-process. AllowAnonymous is --allow-anonymous: no login, for a test.
await using SurlServer server = await SurlServer.StartAsync(
    new SurlServerOptions { ListenUrls = { "kafka://127.0.0.1:0" }, AllowAnonymous = true });

string[] steps = ["created", "paid", "packed", "shipped"];
await RunTheOrderServiceAsync();

// What the test expects the log to hold, oldest first.
string[] expected = [.. steps.Select(step => $"order-1001:{step}")];

switch (scenario)
{
    case "solution":
    case "dropped":
    case "wrong-value":
        return await CompareAsync();
    case "fields":
        await PrintEachRecordsFieldsAsync();
        break;
    case "pages":
        await PrintTheLogInPagesAsync();
        break;
    case "kept":
        await PrintReadsAroundAConsumerAsync();
        break;
    case "past-the-end":
        await PrintReadPastTheEndAsync();
        break;
    case "no-topic":
        await PrintReadOfATopicNobodyWroteToAsync();
        break;
}

return 0;

// The code under test: a service that writes one event for each step of an order. A real service would use a
// Kafka client; Curl.Api cannot produce yet, so the events reach the log through the server's PublishAsync.
async Task RunTheOrderServiceAsync()
{
    foreach (string step in steps)
    {
        bool shouldSkipStep = scenario == "dropped" && step == "packed";
        if (shouldSkipStep)
        {
            continue;
        }

        string status = StatusWrittenFor(step);
        await server.Messages.PublishAsync("orders", Encoding.UTF8.GetBytes($"order-1001:{status}"));
    }
}

string StatusWrittenFor(string step)
{
    bool shouldWriteWrongStatus = scenario == "wrong-value" && step == "paid";
    if (shouldWriteWrongStatus)
    {
        return "refunded";
    }

    return step;
}

async Task PrintEachRecordsFieldsAsync()
{
    SurlLogPage firstRead = await ReadAsync(0);
    foreach (SurlLogRecord record in firstRead.Records)
    {
        string key = record.Key.HasValue ? "set" : "none";
        Console.WriteLine($"offset {record.Offset}: key {key}, value {Text(record)}");
    }

    SurlLogPage all = await ReadAsync(0);
    bool areTimestampsInOrder = all.Records
        .Zip(all.Records.Skip(1), (earlier, later) => earlier.Timestamp <= later.Timestamp)
        .All(isInOrder => isInOrder);
    Console.WriteLine($"timestamps in order: {areTimestampsInOrder}");
}

async Task PrintTheLogInPagesAsync()
{
    long nextOffset = 0;
    bool hasMore = true;
    while (hasMore)
    {
        SurlLogPage page = await server.Messages.ReadLogAsync(
            "orders", fromOffset: nextOffset, limit: 2, cancellationToken: CancellationToken.None);
        string texts = string.Join(", ", page.Records.Select(Text));
        Console.WriteLine($"page from {nextOffset}: {texts}, next {page.NextOffset}, more {page.HasMore}");
        nextOffset = page.NextOffset;
        hasMore = page.HasMore;
    }
}

async Task PrintReadsAroundAConsumerAsync()
{
    SurlLogPage firstRead = await ReadAsync(0);
    Console.WriteLine($"first read: {firstRead.Records.Count} records");
    SurlLogPage secondRead = await ReadAsync(0);
    Console.WriteLine($"second read: {secondRead.Records.Count} records");
    string[] consumed = await ConsumeOrdersFromOffsetTwoAsync();
    Console.WriteLine($"consumer from offset 2: [{string.Join(", ", consumed)}]");
    SurlLogPage thirdRead = await ReadAsync(0);
    Console.WriteLine($"third read: {thirdRead.Records.Count} records");
}

async Task<string[]> ConsumeOrdersFromOffsetTwoAsync()
{
    await using CurlClient client = CurlClient.Create();
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}orders?offset=2");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string values = await new StreamReader(body).ReadToEndAsync();
    return values.Split('\n', StringSplitOptions.RemoveEmptyEntries);
}

async Task PrintReadPastTheEndAsync()
{
    try
    {
        await ReadAsync(9);
    }
    catch (SurlReadRefusedException refused)
    {
        Console.WriteLine($"read from 9: SurlReadRefusedException: {refused.Message}");
    }
}

async Task PrintReadOfATopicNobodyWroteToAsync()
{
    try
    {
        SurlLogPage none = await server.Messages.ReadLogAsync("refunds", fromOffset: 0, cancellationToken: CancellationToken.None);
        Console.WriteLine($"refunds: {none.Records.Count} records, next {none.NextOffset}");
    }
    catch (Exception failure) when (failure is SurlNotFoundException or SurlReadRefusedException)
    {
        Console.WriteLine($"refunds: {failure.GetType().Name}: {failure.Message}");
    }
}

Task<SurlLogPage> ReadAsync(long fromOffset) =>
    server.Messages.ReadLogAsync("orders", fromOffset: fromOffset, cancellationToken: CancellationToken.None);

static string Text(SurlLogRecord record) => Encoding.UTF8.GetString(record.Payload.Span);

// The check: read the whole log, list it, and name what is missing and what is not expected.
async Task<int> CompareAsync()
{
    SurlLogPage page = await ReadAsync(0);
    string[] found = [.. page.Records.Select(Text)];
    foreach (SurlLogRecord record in page.Records)
    {
        Console.WriteLine($"offset {record.Offset}: {Text(record)}");
    }

    string[] missing = [.. expected.Where(expectedEvent => !found.Contains(expectedEvent))];
    string[] unexpected = [.. page.Records
        .Where(record => !expected.Contains(Text(record)))
        .Select(record => $"{Text(record)} at offset {record.Offset}")];
    if (missing.Length > 0)
    {
        Console.WriteLine($"missing: {string.Join(", ", missing)}");
    }

    if (unexpected.Length > 0)
    {
        Console.WriteLine($"unexpected: {string.Join(", ", unexpected)}");
    }

    bool isLogAsExpected = found.SequenceEqual(expected);
    if (!isLogAsExpected)
    {
        Console.WriteLine("FAIL: the log is not what the service should have written");
        return 1;
    }

    Console.WriteLine($"the log holds the {expected.Length} events expected, in order");
    return 0;
}
