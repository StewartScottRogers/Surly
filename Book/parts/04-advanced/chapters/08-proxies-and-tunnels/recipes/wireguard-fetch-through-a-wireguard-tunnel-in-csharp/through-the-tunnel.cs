// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# job fetches from a host on a WireGuard network with Curl.Api and its `wireguard` extension
// option, given only a wg-quick file. A Surl.Api server plays the host, behind wg-peer.py, which plays
// the team's side of the tunnel on a UDP port and hands each connection in it to the server's TCP port.
// Run: dotnet run through-the-tunnel.cs -- <case>
//   fetch            fetch hello.txt from 10.8.0.1 through the tunnel (the default)
//   any-address      fetch from 10.8.0.77 port 1: the peer carries every address in AllowedIPs
//   outside-tunnel   fetch from 127.0.0.1, where the server listens, with the tunnel still given
//   no-resolver      fetch from localhost through the tunnel
//   stranger         a peer that does not know this file's key, with a 3 second connect timeout
//   missing-file     a wg-quick file that does not exist
//   cut-short        a wg-quick file whose peer public key was cut short in pasting
//   https            an https URL: the service behind the peer speaks plain HTTP
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "fetch";

// The host on the team network: a Surl.Api server on a free TCP port, serving one file.
var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
options.Files["hello.txt"] = "hello from the team network\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
int port = server.BoundUrl.Port;
int peerPort = FindFreeUdpPort();

// The wg-quick file names the peer's UDP address; point it at a free UDP port for the peer (a TCP port number may be one Windows keeps back for UDP).
string wireGuardFile = scenario switch
{
    "missing-file" => "missing.conf",
    "cut-short" => "cut-short.conf",
    _ => "wg0.conf",
};
if (File.Exists(wireGuardFile))
{
    string[] lines = File.ReadAllLines(wireGuardFile);
    string[] pointedLines = lines.Select(line => line.StartsWith("Endpoint = ") ? $"Endpoint = 127.0.0.1:{peerPort}" : line).ToArray();
    File.WriteAllLines(wireGuardFile, pointedLines);
}

string url = scenario switch
{
    "any-address" => "http://10.8.0.77:1/hello.txt",
    "outside-tunnel" => $"http://127.0.0.1:{port}/hello.txt",
    "no-resolver" => $"http://localhost:{port}/hello.txt",
    "https" => "https://10.8.0.1/hello.txt",
    _ => "http://10.8.0.1/hello.txt",
};
string? peerFile = scenario switch
{
    "stranger" => "other-peer.conf",
    "missing-file" or "cut-short" or "outside-tunnel" or "no-resolver" => null,
    _ => "peer.conf",
};

using Process? peer = peerFile is null ? null : await StartPeerAsync(peerFile, peerPort, port);
try
{
    // The tunnel is one extension option: its name as `curl --extended-help` gives it, and the file.
    await using CurlClient client = CurlClient.Create(new CurlClientOptions
    {
        ConnectTimeout = scenario == "stranger" ? TimeSpan.FromSeconds(3) : TimeSpan.FromSeconds(20),
    });
    var request = new CurlRequest(HttpMethod.Get, url)
    {
        ExtensionOptions = [new("wireguard", wireGuardFile)],
    };
    Console.WriteLine(await FetchAsync(client, request));
}
finally
{
    // Stop only the peer this program started, by its own process handle.
    peer?.Kill(entireProcessTree: true);
}

return 0;

static async Task<string> FetchAsync(CurlClient client, CurlRequest request)
{
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string text = await new StreamReader(body).ReadToEndAsync();
        return $"{(int)response.StatusCode}, {text.TrimEnd()}";
    }
    catch (CurlException failure)
    {
        return $"CurlException {(int)failure.Code} {failure.Code}: {failure.Message}";
    }
}

static int FindFreeUdpPort()
{
    using var probe = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
    return ((IPEndPoint)probe.Client.LocalEndPoint!).Port;
}

// Starts wg-peer.py with the peer's own file and waits for the line it prints once it listens.
static async Task<Process> StartPeerAsync(string peerFile, int peerPort, int serverPort)
{
    var startInfo = new ProcessStartInfo("python3")
    {
        RedirectStandardOutput = true,
        UseShellExecute = false,
    };
    foreach (string argument in new[] { "wg-peer.py", peerFile, peerPort.ToString(), serverPort.ToString() })
    {
        startInfo.ArgumentList.Add(argument);
    }

    Process peer = Process.Start(startInfo)!;
    string? firstLine = await peer.StandardOutput.ReadLineAsync();
    if (firstLine is null || !firstLine.StartsWith("WireGuard peer on "))
    {
        peer.Kill(entireProcessTree: true);
        throw new InvalidOperationException("the peer wrote no listening line");
    }

    return peer;
}
