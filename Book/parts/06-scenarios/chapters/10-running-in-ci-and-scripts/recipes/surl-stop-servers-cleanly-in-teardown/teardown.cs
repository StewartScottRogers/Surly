// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test with two in-process servers, HTTP and FTP, that throws; its teardown stops every
// server in a finally, so the next run can bind the very same ports.
// Run: dotnet run teardown.cs [-- teardown|no-teardown|clients-last]
//   teardown      clients disposed, then every server stopped (the default)
//   no-teardown   the servers are left running, as a test without a finally leaves them
//   clients-last  the servers are stopped while a client still holds a connection
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Diagnostics;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string mode = args.Length > 0 ? args[0] : "teardown";
bool shouldDisposeClientsFirst = mode == "teardown";
bool shouldStopServers = mode != "no-teardown";

// Set-up: each server on a free port.
var servers = new List<SurlServer>();
CurlClient client = CurlClient.Create();
try
{
    servers.Add(await StartAsync("http://127.0.0.1:0"));
    servers.Add(await StartAsync("ftp://127.0.0.1:0"));
    await RunTheTestAsync(client, servers);
}
catch (CurlException failure)
{
    Console.WriteLine($"the test threw: CurlException {failure.Code} ({(int)failure.Code})");
}
finally
{
    // Teardown: clients first, so no kept-alive connection holds a server up; then every server.
    if (shouldDisposeClientsFirst)
    {
        await client.DisposeAsync();
    }

    if (shouldStopServers)
    {
        await StopEveryServerAsync(servers);
    }
}

try
{
    await StartTheNextRunOnTheSamePortsAsync(servers);
    return 0;
}
catch (SurlServerStartException refused)
{
    Console.WriteLine($"next run refused: {refused.ExitCode} ({(int)refused.ExitCode})");
    return (int)refused.ExitCode;
}
finally
{
    // Clean up what this program left behind, so it leaves nothing running.
    await client.DisposeAsync();
    foreach (SurlServer server in servers)
    {
        await server.DisposeAsync();
    }
}

// The test: a fetch over each. The FTP one throws, since no account lets it log in.
static async Task RunTheTestAsync(CurlClient client, List<SurlServer> servers)
{
    foreach (SurlServer server in servers)
    {
        var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}hello.txt");
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await response.Body.DisposeAsync();
        Console.WriteLine($"{server.BoundUrl.Scheme}: {response.StatusCode}");
    }
}

// Each stop in its own try, so one failure cannot leave the rest running.
static async Task StopEveryServerAsync(List<SurlServer> servers)
{
    var clock = Stopwatch.StartNew();
    var exitCodes = new List<SurlExitCode>();
    foreach (SurlServer server in servers)
    {
        try
        {
            exitCodes.Add(await server.StopAsync());
        }
        catch (Exception stopFailure)
        {
            Console.WriteLine($"stop failed: {stopFailure.Message}");
        }
    }

    bool isUnderThreeSeconds = clock.Elapsed < TimeSpan.FromSeconds(3);
    string underOrOver = isUnderThreeSeconds ? "under" : "over";
    Console.WriteLine($"teardown: {string.Join(", ", exitCodes)}, {underOrOver} 3 s");
}

// The next run asks for the very same ports.
static async Task StartTheNextRunOnTheSamePortsAsync(List<SurlServer> servers)
{
    foreach (SurlServer server in servers)
    {
        await using SurlServer next = await StartAsync(server.BoundUrl.ToString());
        Console.WriteLine($"next run bound {next.BoundUrl.Scheme} on the same port");
    }
}

// A server on one listen URL, serving hello.txt from memory.
static async Task<SurlServer> StartAsync(string listenUrl)
{
    var options = new SurlServerOptions { ListenUrls = { listenUrl } };
    options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
    return await SurlServer.StartAsync(options);
}
