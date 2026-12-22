// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Fetches a file from Surl.Api through a Hyper-V socket with Curl.Api. No virtual machine runs here, so
// the guest's service is played by a relay on a Hyper-V socket in this machine's loopback partition.
// Run: dotnet run through-a-vm-socket.cs -- <case>
//   fetch               fetch hello.txt through the socket (the default)
//   any-host            fetch through the socket with a URL whose host and port do not exist
//   nothing-listening   open the socket with no relay behind it
//   no-vsock            name a vsock, which Windows does not give a program
//   not-an-address      give VmSocket a value that is no address
//   no-wildcard         give VmSocket the all-zero GUID
//   not-with-unix       give VmSocket and UnixSocketPath together
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Net;
using System.Net.Sockets;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "fetch";

// The server: Surl.Api in this process, on a free TCP port.
var serverOptions = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
serverOptions.Files["hello.txt"] = "hello from the guest\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(serverOptions);
int serverPort = server.BoundUrl.Port;

// The service GUID is the server's port in the vsock template: <port in hex>-facb-11e6-bd58-64006a7986d3.
string serviceGuid = $"{serverPort:x8}-facb-11e6-bd58-64006a7986d3";
string socketAddress = $"loopback:{serviceGuid}";

var request = new CurlRequest(HttpMethod.Get, "http://localhost/hello.txt");
using var relayStop = new CancellationTokenSource();
Task relay = Task.CompletedTask;

switch (scenario)
{
    case "fetch":
        relay = StartRelay(serviceGuid, serverPort, relayStop.Token);
        break;
    case "any-host":
        relay = StartRelay(serviceGuid, serverPort, relayStop.Token);
        request = new CurlRequest(HttpMethod.Get, "http://guest.example:1/hello.txt");
        break;
    case "nothing-listening":
        break;
    case "no-vsock":
        socketAddress = $"host:{serverPort}";
        break;
    case "not-an-address":
        socketAddress = "guest";
        break;
    case "no-wildcard":
        socketAddress = $"00000000-0000-0000-0000-000000000000:{serviceGuid}";
        break;
    case "not-with-unix":
        request = request with { Network = new CurlNetworkOptions { UnixSocketPath = "surl.sock" } };
        break;
}

// The client: VmSocket is curl's --vm-socket, named as curl --extended-help names it.
request = request with { ExtensionOptions = [new("vm-socket", socketAddress)] };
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

static Task StartRelay(string serviceGuid, int serverPort, CancellationToken stop)
{
    var listener = new Socket(HyperVSocketEndPoint.HyperV, SocketType.Stream, HyperVSocketEndPoint.Raw);
    listener.Bind(new HyperVSocketEndPoint(HyperVSocketEndPoint.Loopback, Guid.Parse(serviceGuid)));
    listener.Listen(4);
    Console.WriteLine($"relaying Hyper-V socket loopback:{serviceGuid} to 127.0.0.1:{serverPort}");
    return RelayEachConnectionAsync(listener, serverPort, stop);
}

static async Task RelayEachConnectionAsync(Socket listener, int serverPort, CancellationToken stop)
{
    using (listener)
    {
        try
        {
            while (true)
            {
                Socket guest = await listener.AcceptAsync(stop);
                await RelayOneConnectionAsync(guest, serverPort, stop);
            }
        }
        catch (OperationCanceledException)
        {
            // The test is over: the relay stops listening.
        }
    }
}

static async Task RelayOneConnectionAsync(Socket guest, int serverPort, CancellationToken stop)
{
    using var guestStream = new NetworkStream(guest, ownsSocket: true);
    using var toServer = new TcpClient();
    await toServer.ConnectAsync(IPAddress.Loopback, serverPort, stop);
    NetworkStream serverStream = toServer.GetStream();

    Task requestToServer = guestStream.CopyToAsync(serverStream, stop);
    Task answerToGuest = serverStream.CopyToAsync(guestStream, stop);

    // The server ends its side when its answer is complete: send the rest of the answer, then end the guest's.
    await answerToGuest;
    guest.Shutdown(SocketShutdown.Send);
    await Task.WhenAny(requestToServer, Task.Delay(100, stop));
}

/// <summary>A Hyper-V socket address: .NET has none, so this one writes SOCKADDR_HV itself.</summary>
sealed class HyperVSocketEndPoint(Guid vmId, Guid serviceId) : EndPoint
{
    public const AddressFamily HyperV = (AddressFamily)34;
    public const ProtocolType Raw = (ProtocolType)1;

    /// <summary>The partition of this machine itself, which curl's --vm-socket calls "loopback".</summary>
    public static readonly Guid Loopback = new("e0e16197-dd56-4a10-9195-5ee7a155a838");

    public override AddressFamily AddressFamily => HyperV;

    // The family (34), two reserved bytes, the VM ID and the service ID.
    public override SocketAddress Serialize()
    {
        var address = new SocketAddress(HyperV, 36);
        byte[] vmBytes = vmId.ToByteArray();
        byte[] serviceBytes = serviceId.ToByteArray();
        for (int index = 0; index < 16; index++)
        {
            address[4 + index] = vmBytes[index];
            address[20 + index] = serviceBytes[index];
        }

        return address;
    }

    public override EndPoint Create(SocketAddress address) => this;
}
