// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Surl.Api serves one file on a Windows named pipe whose name it chooses, and a client on the same
// machine fetches it through that pipe.
// Run: dotnet run serve-on-a-pipe.cs -- <case>
//   fetch         fetch with Curl.Api, and look at who the server says called (the default)
//   http-client   fetch with .NET's own HttpClient over a NamedPipeClientStream
//   no-port       fetch the listen URL over TCP, without the pipe
//   side-by-side  start two servers at once and compare their pipes
//   named         ask for a name that another server has already
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.IO.Pipes;
using System.Net;
using System.Net.Sockets;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "fetch";

// The listen URL picks the protocol and is what a client puts in its request; it opens no port. The
// no-port case gives one that no other program answers on, so nothing on port 80 is mistaken for surl.
string listenUrl = scenario is "no-port" ? $"http://localhost:{FreePort()}/" : "http://localhost/";

try
{
    await using SurlServer server = await StartOnPipeAsync("*", listenUrl);
    Console.WriteLine($"the server chose a pipe: {server.BoundNamedPipe!.StartsWith(@"\\.\pipe\surl-")}");
    switch (scenario)
    {
        case "fetch":
            Console.Write(await FetchWithCurlAsync(server, server.BoundNamedPipe));
            Console.WriteLine($"client: {server.Exchanges[0].Client}".Replace(PipeNameOf(server), "<name>"));
            break;
        case "http-client":
            Console.Write(await FetchWithHttpClientAsync(server));
            break;
        case "no-port":
            Console.WriteLine(await FetchWithCurlAsync(server, pipePath: null));
            break;
        case "side-by-side":
            await using (SurlServer secondServer = await StartOnPipeAsync("*", listenUrl))
            {
                Console.WriteLine($"same pipe: {server.BoundNamedPipe == secondServer.BoundNamedPipe}");
                Console.WriteLine($"same URL: {server.BoundUrl == secondServer.BoundUrl}");
            }

            break;
        case "named":
            await using (await StartOnPipeAsync(PipeNameOf(server), listenUrl))
            {
                Console.WriteLine("both started");
            }

            break;
    }
}
catch (SurlServerStartException refusal)
{
    Console.WriteLine($"not started, {(int)refusal.ExitCode}: {refusal.Message}");
}

return 0;

static async Task<SurlServer> StartOnPipeAsync(string pipeName, string listenUrl)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { listenUrl },
        NamedPipe = pipeName,
        RecordExchanges = true,
    };
    options.Files["hello.txt"] = "hello over a pipe\n"u8.ToArray();
    return await SurlServer.StartAsync(options);
}

static int FreePort()
{
    using var probe = new TcpListener(IPAddress.Loopback, 0);
    probe.Start();
    return ((IPEndPoint)probe.LocalEndpoint).Port;
}

static string PipeNameOf(SurlServer server) => server.BoundNamedPipe![@"\\.\pipe\".Length..];

static async Task<string> FetchWithCurlAsync(SurlServer server, string? pipePath)
{
    await using CurlClient client = CurlClient.Create();
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}hello.txt");
    if (pipePath is not null)
    {
        request = request with { ExtensionOptions = [new("npipe", pipePath)] };
    }

    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        return await new StreamReader(body).ReadToEndAsync();
    }
    catch (CurlException failure)
    {
        return $"CurlException {(int)failure.Code} {failure.Code}";
    }
}

// Any client that can use a stream will do: here HttpClient, given the pipe to connect to.
static async Task<string> FetchWithHttpClientAsync(SurlServer server)
{
    using var handler = new SocketsHttpHandler
    {
        ConnectCallback = async (_, cancellation) =>
        {
            var pipe = new NamedPipeClientStream(".", PipeNameOf(server), PipeDirection.InOut, PipeOptions.Asynchronous);
            await pipe.ConnectAsync(cancellation);
            return pipe;
        },
    };
    using var client = new HttpClient(handler);
    return await client.GetStringAsync($"{server.BoundUrl}hello.txt");
}
