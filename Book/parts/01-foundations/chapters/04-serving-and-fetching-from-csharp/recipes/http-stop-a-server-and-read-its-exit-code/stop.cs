// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Stops an in-process Surl.Api server explicitly and fails the run unless it stopped Ok.
// Run: dotnet run stop.cs [-- case]
//   stop          serve, fetch, stop, and fetch again (the default)
//   twice         stop the same server twice
//   client-open   stop while a client still holds its kept-alive connection
//   folder        serve site/ from disk, stop, and start a new server on the same folder
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Diagnostics;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string caseName = args.Length > 0 ? args[0] : "stop";

var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
if (caseName == "folder")
{
    options.DataDirectory = "site";
}
else
{
    options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
}

SurlServer server = await SurlServer.StartAsync(options);
string url = $"{server.BoundUrl}hello.txt";

// Each fetch has a client of its own, disposed with its connection once the fetch is done.
// client-open keeps one client, and its connection, past the stop.
CurlClient? keptOpenClient = caseName == "client-open" ? CurlClient.Create() : null;
await FetchAsync("before stop", url, keptOpenClient);

// Stop explicitly: StopAsync returns the exit code a surl process would have exited with.
Stopwatch clock = Stopwatch.StartNew();
SurlExitCode exitCode = await server.StopAsync();
string underOrOver = clock.Elapsed.TotalSeconds < 3 ? "under" : "over";
Console.WriteLine($"StopAsync: {exitCode} ({(int)exitCode}), {underOrOver} 3 s");

switch (caseName)
{
    case "twice":
        Console.WriteLine($"StopAsync again: {await server.StopAsync()}");
        break;

    case "folder":
        // The folder's lock went with the server, so a new server may take it.
        await using (SurlServer next = await SurlServer.StartAsync(options))
        {
            await FetchAsync("new server", $"{next.BoundUrl}hello.txt", sharedClient: null);
        }

        break;

    case "stop":
        await FetchAsync("after stop", url, sharedClient: null);
        break;
}

if (keptOpenClient is not null)
{
    await keptOpenClient.DisposeAsync();
}

// Fail the run unless serving went right: 0 for Ok, surl's own code otherwise.
return exitCode == SurlExitCode.Ok ? 0 : (int)exitCode;

static async Task FetchAsync(string when, string url, CurlClient? sharedClient)
{
    CurlClient client = sharedClient ?? CurlClient.Create();
    try
    {
        var request = new CurlRequest(HttpMethod.Get, url);
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        var reader = new StreamReader(body);
        string text = (await reader.ReadToEndAsync()).TrimEnd();
        Console.WriteLine($"{when}: {response.StatusCode} {text}");
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{when}: CurlException {(int)failure.Code} ({failure.Code})");
    }
    finally
    {
        bool shouldDisposeClient = sharedClient is null;
        if (shouldDisposeClient)
        {
            await client.DisposeAsync();
        }
    }
}
