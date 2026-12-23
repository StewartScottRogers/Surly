// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Serves a file on a Unix domain socket with Surl.Api and fetches it through the socket with Curl.Api.
// Run: dotnet run on-a-socket.cs -- <case> <port>
//   fetch        serve on surl.sock and fetch hello.txt through it (the default)
//   any-host     fetch through the socket with a URL whose host does not exist
//   no-tcp       fetch the listen URL over TCP, without the socket
//   file-exists  start on a path where a file already is
//   two-urls     start with two listen URLs on one socket
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "fetch";
string port = args.Length > 1 ? args[1] : "8080";
string listenUrl = $"http://localhost:{port}/";
// Each case has its own socket file, so one that fails cannot leave a file in the next one's way.
string socketPath = SocketPathFor(scenario);

// The server: surl's --unix-socket, as surl's own words. The listen URL names the server; no port opens.
var options = new SurlServerOptions
{
    ListenUrls = { listenUrl },
    AdditionalArguments = { "--unix-socket", socketPath },
};
if (scenario == "two-urls")
{
    options.ListenUrls.Add("http://localhost:8081/");
}

options.Files["hello.txt"] = "hello over a socket\n"u8.ToArray();
SurlServer server;
try
{
    server = await SurlServer.StartAsync(options);
}
catch (SurlServerStartException refusal)
{
    PrintRefusal(refusal, scenario, socketPath);
    return 1;
}

Console.WriteLine($"listening on {server.BoundUrl}, socket file there: {File.Exists(socketPath)}");

// The client: the request names a URL, and UnixSocketPath says where to connect instead.
string fileUrl = scenario == "any-host" ? "http://files.example/hello.txt" : $"{listenUrl}hello.txt";
CurlNetworkOptions? network = scenario == "no-tcp" ? null : new CurlNetworkOptions { UnixSocketPath = socketPath };
try
{
    await FetchAsync(fileUrl, network);
}
finally
{
    // Stopping the server in process removes the socket file it made, whatever the request did.
    SurlExitCode stopCode = await server.StopAsync();
    Console.WriteLine($"stopped: {stopCode}, socket file there: {File.Exists(socketPath)}");
}

return 0;

static string SocketPathFor(string scenario) => scenario switch
{
    "fetch" => "surl.sock",
    "file-exists" => "taken.sock",
    _ => $"{scenario}.sock",
};

static void PrintRefusal(SurlServerStartException refusal, string scenario, string socketPath)
{
    Console.WriteLine($"refused: {refusal.ExitCode} {refusal.Message}");
    if (scenario == "file-exists")
    {
        string fileContents = File.ReadAllText(socketPath).TrimEnd();
        Console.WriteLine($"{socketPath} still holds: {fileContents}");
    }
}

static async Task FetchAsync(string fileUrl, CurlNetworkOptions? network)
{
    await using CurlClient client = CurlClient.Create();
    try
    {
        var request = new CurlRequest(HttpMethod.Get, fileUrl) { Network = network };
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
