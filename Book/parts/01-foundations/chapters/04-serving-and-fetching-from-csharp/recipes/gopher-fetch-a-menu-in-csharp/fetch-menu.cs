// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Serves a small folder over Gopher with Surl.Api, fetches menus and files with Curl.Api, and parses each
// menu into its entries.
// Run: dotnet run fetch-menu.cs [-- off] <path>...
//   <path>   a Gopher URL path: "" for the root menu, 0/hello.txt for a file, 1/notes for a sub-menu
//   off      first argument: the server is started without ListDirectories
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Diagnostics;
using System.Text;
using Curl.Api;
using Surl.Api;

bool shouldListDirectories = args.FirstOrDefault() != "off";
string[] gopherPaths = args
    .Where(argument => argument != "off")
    .DefaultIfEmpty("")
    .ToArray();

// The server, in-process, on a free port, with a file, a folder and a dot file.
var options = new SurlServerOptions
{
    ListenUrls = { "gopher://127.0.0.1:0" },
    ListDirectories = shouldListDirectories,
    RecordExchanges = true,
};
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
options.Files["notes/today.txt"] = "nothing happened\n"u8.ToArray();
options.Files[".secret"] = "not for you\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);

await using CurlClient client = CurlClient.Create();
foreach (string gopherPath in gopherPaths)
{
    string reply = await FetchAsync(gopherPath);

    // What the server received: the selector alone, without the item type the URL carried.
    await WaitForEveryExchangeToEndAsync();
    string selector = Encoding.ASCII.GetString(server.Exchanges[^1].Received).Trim();
    Console.WriteLine($"== /{gopherPath} (server received '{selector}')");

    // A menu is printed entry by entry; anything else is the bytes of a file.
    bool isMenu = gopherPath is "" or ['1', '/', ..] || reply.StartsWith('3');
    if (isMenu)
    {
        PrintMenu(reply);
    }
    else
    {
        Console.Write(reply);
    }
}

return 0;

async Task<string> FetchAsync(string gopherPath)
{
    var request = new CurlRequest(HttpMethod.Get, server.BoundUrl + gopherPath);
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    var reader = new StreamReader(body);
    return await reader.ReadToEndAsync();
}

// A menu is lines of "<type><display>TAB<selector>TAB<host>TAB<port>", each ended by CR LF, and a
// line holding a dot.
void PrintMenu(string menu)
{
    IEnumerable<string> entries = menu
        .Split("\r\n")
        .TakeWhile(line => line != ".");
    foreach (string entry in entries)
    {
        char itemType = entry[0];
        string[] fields = entry[1..].Split('\t');
        string displayName = fields[0];
        string entrySelector = fields[1];
        string host = fields[2];
        string port = fields[3];

        // The port in an entry is the one the server listens on, so it is shown by name.
        bool isBoundPort = port == server.BoundUrl.Port.ToString();
        string shownPort = isBoundPort ? "<bound>" : port;
        Console.WriteLine($"type {itemType}: {displayName} -> '{entrySelector}' on {host}:{shownPort}");
    }
}

// The server records an exchange a moment after the client has gone, so wait (at most 10 s) until
// every exchange it started has ended before reading the record.
async Task WaitForEveryExchangeToEndAsync()
{
    var startedQuery = new SurlEventQuery { Kind = SurlEventKind.ExchangeStarted };
    var endedQuery = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded };
    Stopwatch waited = Stopwatch.StartNew();
    while (HasExchangeStillOpen() && waited.Elapsed.TotalSeconds < 10)
    {
        await Task.Delay(100);
    }

    bool HasExchangeStillOpen() => server.FindEvents(endedQuery).Count < server.FindEvents(startedQuery).Count;
}
