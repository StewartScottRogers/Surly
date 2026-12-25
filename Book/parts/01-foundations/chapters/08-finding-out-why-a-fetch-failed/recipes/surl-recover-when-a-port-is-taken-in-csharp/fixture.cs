// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test fixture asks Surl.Api for a fixed port; if the port is taken it catches the refusal
// and starts again on port 0. Run: dotnet run fixture.cs -- [case]
//   taken   another listener holds the port first (the default)
//   free    nothing holds it
//   bad     the port is 70000, which is no port at all
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Net;
using System.Net.Sockets;
using Curl.Api;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "taken";

// The fixed port the fixture wants. In "taken", something else, a plain TcpListener, holds it first.
var portHolder = new TcpListener(IPAddress.Loopback, 0);
portHolder.Start();
int fixedPort = scenario == "bad" ? 70000 : ((IPEndPoint)portHolder.LocalEndpoint).Port;
if (scenario != "taken")
{
    portHolder.Stop();
}

SurlServer server;
try
{
    server = await StartServerOnAsync(fixedPort);
}
catch (SurlServerStartException refused) when (refused.ExitCode == SurlExitCode.BindFailed)
{
    // 45: the port is taken. Port 0 asks the system for a free one; BoundUrl says which.
    PrintRefusal(refused);
    server = await StartServerOnAsync(0);
}
catch (SurlServerStartException refused)
{
    // Any other refusal is a mistake port 0 would not fix: pass on the exit code surl would exit with.
    PrintRefusal(refused);
    return (int)refused.ExitCode;
}

await using (server)
{
    Console.WriteLine($"started on {DescribeBoundPort(server.BoundUrl.Port, fixedPort)}");

    // The server is up wherever it landed: fetch the file from the URL it bound.
    await FetchFileAsync($"{server.BoundUrl}hello.txt");
}

portHolder.Stop();
return 0;

// One server with one file in memory, on the loopback address and the given port.
static Task<SurlServer> StartServerOnAsync(int port)
{
    var options = new SurlServerOptions { ListenUrls = { $"http://127.0.0.1:{port}" } };
    options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
    return SurlServer.StartAsync(options);
}

static void PrintRefusal(SurlServerStartException refused)
{
    Console.WriteLine($"refused: {refused.ExitCode} ({(int)refused.ExitCode})");
    Console.WriteLine($"surl: {refused.Message}");
}

static string DescribeBoundPort(int boundPort, int portAskedFor)
{
    if (boundPort == portAskedFor)
    {
        return "the port asked for";
    }

    bool isARealPort = boundPort > 0;
    return isARealPort ? "another port, not 0" : "another port, 0";
}

static async Task FetchFileAsync(string fileUrl)
{
    await using CurlClient client = CurlClient.Create();
    CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, fileUrl), CancellationToken.None);
    await using Stream body = response.Body;
    string content = await new StreamReader(body).ReadToEndAsync();
    Console.Write($"{response.StatusCode} {response.ReasonPhrase}, {content}");
}
