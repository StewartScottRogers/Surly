// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Fetches a file from Surl.Api through a Windows named pipe with Curl.Api. Surl.Api has no named-pipe
// listener, so a relay in this program plays the Windows service: it makes the pipe and carries each
// connection to Surl.Api's TCP port.
// Run: dotnet run through-a-pipe.cs -- <case>
//   fetch               fetch hello.txt through the pipe (the default)
//   any-host            fetch through the pipe with a URL whose host and port do not exist
//   nothing-listening   open a pipe that nothing has made
//   bare-name           give the pipe's name without \\.\pipe\
//   not-with-unix       give a pipe and UnixSocketPath together
//   tls                 fetch an https URL through the pipe
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.IO.Pipes;
using System.Net;
using System.Net.Sockets;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "fetch";

// The server: Surl.Api in this process, on a free TCP port.
var serverOptions = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
serverOptions.Files["hello.txt"] = "hello over a pipe\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(serverOptions);
int serverPort = server.BoundUrl.Port;

// The pipe takes its name from the server's port, so cases that run together never share one.
string pipeName = $"surly-{serverPort}";
string pipePath = $@"\\.\pipe\{pipeName}";

var request = new CurlRequest(HttpMethod.Get, "http://localhost/hello.txt");
using var relayStop = new CancellationTokenSource();
Task relay = Task.CompletedTask;
string npipeValue = pipePath;

switch (scenario)
{
    case "fetch":
        relay = StartRelay(pipeName, serverPort, relayStop.Token);
        break;
    case "any-host":
        relay = StartRelay(pipeName, serverPort, relayStop.Token);
        request = new CurlRequest(HttpMethod.Get, "http://files.example:1/hello.txt");
        break;
    case "nothing-listening":
        break;
    case "bare-name":
        npipeValue = pipeName;
        break;
    case "not-with-unix":
        request = request with { Network = new CurlNetworkOptions { UnixSocketPath = "surl.sock" } };
        break;
    case "tls":
        relay = StartRelay(pipeName, serverPort, relayStop.Token);
        request = new CurlRequest(HttpMethod.Get, "https://localhost/hello.txt");
        break;
}

// The client: npipe is curl's --npipe, named as curl --extended-help names it.
request = request with { ExtensionOptions = [new("npipe", npipeValue)] };
try
{
    await using CurlClient client = CurlClient.Create();
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string text = await new StreamReader(body).ReadToEndAsync();
    Console.Write($"{response.StatusCode} {text}");
}
catch (CurlException failure)
{
    Console.WriteLine($"{failure.Code}: {failure.Message}");
}
finally
{
    relayStop.Cancel();
    await relay;
    SurlExitCode stopCode = await server.StopAsync();
    Console.WriteLine($"stopped: {stopCode}");
}

return 0;

static Task StartRelay(string pipeName, int serverPort, CancellationToken stop)
{
    // The first pipe instance exists before this method returns, so a request sent next finds it.
    NamedPipeServerStream firstInstance = NewPipeInstance(pipeName);
    Console.WriteLine($@"relaying \\.\pipe\{pipeName} to 127.0.0.1:{serverPort}");
    return RelayEachConnectionAsync(firstInstance, pipeName, serverPort, stop);
}

static NamedPipeServerStream NewPipeInstance(string pipeName) =>
    new(pipeName, PipeDirection.InOut, NamedPipeServerStream.MaxAllowedServerInstances, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);

static async Task RelayEachConnectionAsync(NamedPipeServerStream pipe, string pipeName, int serverPort, CancellationToken stop)
{
    try
    {
        while (true)
        {
            await pipe.WaitForConnectionAsync(stop);
            await RelayOneConnectionAsync(pipe, serverPort, stop);
            pipe = NewPipeInstance(pipeName);
        }
    }
    catch (OperationCanceledException)
    {
        // The test is over: the relay stops listening.
    }
    finally
    {
        pipe.Dispose();
    }
}

static async Task RelayOneConnectionAsync(NamedPipeServerStream pipe, int serverPort, CancellationToken stop)
{
    using (pipe)
    using (var toServer = new TcpClient())
    {
        await toServer.ConnectAsync(IPAddress.Loopback, serverPort, stop);
        NetworkStream serverStream = toServer.GetStream();

        Task requestToServer = pipe.CopyToAsync(serverStream, stop);
        Task answerToClient = serverStream.CopyToAsync(pipe, stop);
        try
        {
            // The server ends its side when its answer is complete: let the client read all of it, then close the pipe.
            await Task.WhenAny(requestToServer, answerToClient);
            await answerToClient;
            pipe.WaitForPipeDrain();
        }
        catch (IOException)
        {
            // The client closed the pipe or the server dropped the connection mid-way: this connection is over.
        }
    }
}
