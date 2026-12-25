// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Fetches a file from Surl.Api over a Hyper-V socket with Curl.Api. No virtual machine runs here, so
// the server listens in this machine's loopback partition, where the guest's service would be.
// Run: dotnet run through-a-vm-socket.cs -- <case>
//   fetch               fetch hello.txt through the socket (the default)
//   any-host            fetch through the socket with a URL whose host and port do not exist
//   nothing-listening   open the socket with no server on it
//   no-vsock            name a vsock, which Windows does not give a program
//   not-an-address      give vm-socket a value that is no address
//   no-wildcard         give vm-socket the all-zero GUID
//   not-with-unix       give vm-socket and UnixSocketPath together
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "fetch";

// A Hyper-V service is named by a GUID; a new one for each run is one nothing else listens on.
var serviceGuid = Guid.NewGuid();
string helloUrl = "http://localhost/hello.txt";

switch (scenario)
{
    case "fetch":
        await FetchFromServerAsync(serviceGuid, helloUrl);
        break;
    case "any-host":
        await FetchFromServerAsync(serviceGuid, "http://guest.example:1/hello.txt");
        break;
    case "nothing-listening":
        await FetchThroughVmSocketAsync($"loopback:{serviceGuid}", helloUrl);
        break;
    case "no-vsock":
        await FetchThroughVmSocketAsync("host:5000", helloUrl);
        break;
    case "not-an-address":
        await FetchThroughVmSocketAsync("guest", helloUrl);
        break;
    case "no-wildcard":
        await FetchThroughVmSocketAsync($"{Guid.Empty}:{serviceGuid}", helloUrl);
        break;
    case "not-with-unix":
        var unixSocket = new CurlNetworkOptions { UnixSocketPath = "surl.sock" };
        await FetchThroughVmSocketAsync($"loopback:{serviceGuid}", helloUrl, unixSocket);
        break;
    default:
        throw new ArgumentException($"no such case: {scenario}");
}

return 0;

// The server: VmSocket is surl's --vm-socket. It listens on the socket instead of a TCP port.
static async Task FetchFromServerAsync(Guid serviceGuid, string url)
{
    var serverOptions = new SurlServerOptions
    {
        ListenUrls = { "http://localhost/" },
        VmSocket = $"hyperv:loopback:{serviceGuid}",
    };
    serverOptions.Files["hello.txt"] = "hello from the guest\n"u8.ToArray();
    await using SurlServer server = await SurlServer.StartAsync(serverOptions);

    await FetchThroughVmSocketAsync($"loopback:{serviceGuid}", url);

    SurlExitCode stopCode = await server.StopAsync();
    Console.WriteLine($"stopped: {stopCode}");
}

// The client: vm-socket is curl's --vm-socket, named as curl --extended-help names it.
static async Task FetchThroughVmSocketAsync(string socketAddress, string url, CurlNetworkOptions? network = null)
{
    var request = new CurlRequest(HttpMethod.Get, url)
    {
        ExtensionOptions = [new("vm-socket", socketAddress)],
    };
    if (network is not null)
    {
        request = request with { Network = network };
    }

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
}
