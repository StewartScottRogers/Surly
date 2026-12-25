// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Three clients use one in-process server at once; one sends a malformed request. The test walks
// the server's recorded exchanges for the answer 400 and prints the client endpoint and the bytes
// of the request that caused it.
// Run: dotnet run program.cs -- <billing port> <search port> <reports port> [record]
//   the three ports are the local ports each client connects from, so the record can be matched to them
//   record   what the record holds for each connection, instead of the search for the 400
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Surl.Api;

var portByClientName = new Dictionary<string, int>
{
    ["billing"] = int.Parse(args[0]),
    ["search"] = int.Parse(args[1]),
    ["reports"] = int.Parse(args[2]),
};
string scenario = args.Length > 3 ? args[3] : "find";

var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, RecordExchanges = true };
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);

// The clients, side by side. Each has its own CurlClient, so its own connection, from its own local port.
// The search client's last request carries a header whose name has a space in it.
string[][] statusCodesByClient = await Task.WhenAll(
    RunClientAsync("billing", 5, isMisbehaving: false),
    RunClientAsync("search", 3, isMisbehaving: true),
    RunClientAsync("reports", 5, isMisbehaving: false));
IEnumerable<string> statusSummaries = portByClientName.Keys
    .Zip(statusCodesByClient, (clientName, statusCodes) => $"{clientName} {string.Join(" ", statusCodes)}");
Console.WriteLine($"statuses: {string.Join("; ", statusSummaries)}");

// The server's record: one SurlExchangeRecord per connection, its chunks in the order they crossed.
IReadOnlyList<SurlExchangeRecord> exchanges = server.Exchanges;
if (scenario == "record")
{
    PrintEachConnection(exchanges);
    return 0;
}

int badRequestCount = 0;
foreach (SurlExchangeRecord exchange in exchanges)
{
    badRequestCount += PrintBadRequests(exchange);
}

Console.WriteLine($"answers of 400 in {exchanges.Count} exchanges: {badRequestCount}");
return 0;

int ClientPortOf(SurlExchangeRecord exchange)
{
    string clientEndpoint = exchange.Client.ToString()!;
    return int.Parse(clientEndpoint.Split(':')[^1]);
}

string ClientNameOf(SurlExchangeRecord exchange)
{
    int clientPort = ClientPortOf(exchange);
    return portByClientName.First(entry => entry.Value == clientPort).Key;
}

void PrintEachConnection(IReadOnlyList<SurlExchangeRecord> exchanges)
{
    Console.WriteLine($"exchanges: {exchanges.Count}");
    foreach (SurlExchangeRecord exchange in exchanges.OrderBy(ClientNameOf))
    {
        int requestCount = Encoding.ASCII.GetString(exchange.Received)
            .Split("\r\n")
            .Count(line => line.StartsWith("GET "));
        Console.WriteLine($"{ClientNameOf(exchange)}: one exchange from 127.0.0.1, {requestCount} requests");
    }
}

// Walk the exchange: a received chunk that starts with a request line is a request; a sent chunk
// that starts with "HTTP/1.1 400" is the answer to the last one.
int PrintBadRequests(SurlExchangeRecord exchange)
{
    int badRequestCount = 0;
    byte[] lastRequest = [];
    foreach (SurlExchangeChunk chunk in exchange.Chunks)
    {
        string text = Encoding.ASCII.GetString(chunk.Bytes.Span);
        bool isRequestHead = chunk.Direction == SurlExchangeDirection.Received && text.StartsWith("GET ", StringComparison.Ordinal);
        bool isBadRequestAnswer = chunk.Direction == SurlExchangeDirection.Sent && text.StartsWith("HTTP/1.1 400 ", StringComparison.Ordinal);

        if (isRequestHead)
        {
            lastRequest = chunk.Bytes.ToArray();
            continue;
        }

        if (isBadRequestAnswer)
        {
            badRequestCount++;
            PrintBadRequest(exchange, lastRequest);
        }
    }

    return badRequestCount;
}

void PrintBadRequest(SurlExchangeRecord exchange, byte[] request)
{
    Console.WriteLine($"answered 400: exchange {exchange.ExchangeId}, client {exchange.Client}");
    Console.WriteLine($"that is the {ClientNameOf(exchange)} client's port");
    Console.WriteLine($"request, {request.Length} bytes:");

    IEnumerable<string> headLines = Encoding.ASCII.GetString(request)
        .Split("\r\n")
        .TakeWhile(line => line.Length > 0);
    foreach (string line in headLines)
    {
        Console.WriteLine($"  {line}");
    }
}

async Task<string[]> RunClientAsync(string clientName, int requestCount, bool isMisbehaving)
{
    var clientOptions = new CurlClientOptions { Network = new CurlNetworkOptions { LocalPort = portByClientName[clientName] } };
    await using CurlClient client = CurlClient.Create(clientOptions);
    var statusCodes = new List<string>();
    for (int requestNumber = 1; requestNumber <= requestCount; requestNumber++)
    {
        bool isLastRequest = requestNumber == requestCount;
        var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}hello.txt");
        if (isMisbehaving && isLastRequest)
        {
            request = request with { Headers = [new("X-Request ID", "7")] };
        }

        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using (Stream body = response.Body)
        {
            await body.CopyToAsync(Stream.Null);
        }

        statusCodes.Add(response.StatusCode.ToString());
    }

    return statusCodes.ToArray();
}
