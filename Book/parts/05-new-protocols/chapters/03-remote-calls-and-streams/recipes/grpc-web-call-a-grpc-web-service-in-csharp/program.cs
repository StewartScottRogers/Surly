// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Calls a gRPC-Web method through Curl.Api's extension option grpc-web and fails the call when the
// reply's grpc-status is not 0. The service is a small HttpListener inside this program, because
// Surl.Api has no gRPC-Web server. It has one method, greet.v1.Greeter/SayHello.
// Run: dotnet run program.cs [-- greet | nameless | unknown | no-status | compressed | sent | plain]
#:package Surly.Curl.Api@0.4.0-preview.22

using System.Net;
using System.Net.Sockets;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;

const string GrpcWeb = "application/grpc-web+proto";

string scenario = args.Length == 0 ? "greet" : args[0];

int port = FindFreePort();
using var listener = new HttpListener();
listener.Prefixes.Add($"http://127.0.0.1:{port}/");
listener.Start();
string? seenHeaders = null;
string? seenBody = null;
_ = Task.Run(ServeUntilStopped);

string path = scenario switch
{
    "nameless" => "/greet.v1.Greeter/SayHello",
    "unknown" => "/greet.v1.Greeter/Wave",
    "no-status" => "/broken/NoStatus",
    "compressed" => "/broken/Compressed",
    _ => "/greet.v1.Greeter/SayHello",
};
byte[] requestMessage = scenario == "nameless" ? [] : [0x0A, 0x03, (byte)'A', (byte)'d', (byte)'a'];

await using CurlClient client = CurlClient.Create();
var request = new CurlRequest(HttpMethod.Post, $"http://127.0.0.1:{port}{path}")
{
    ExtensionOptions = scenario == "plain" ? [] : [new("grpc-web", null)],
    Body = requestMessage,
};

int exitCode = 0;
try
{
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    using var copy = new MemoryStream();
    await body.CopyToAsync(copy);
    byte[] replyMessage = copy.ToArray();
    Console.WriteLine($"status: {response.StatusCode}");
    Console.WriteLine($"reply bytes: {Convert.ToHexString(replyMessage)}");
    if (scenario != "plain")
    {
        Console.WriteLine($"greeting: {Encoding.UTF8.GetString(replyMessage[2..])}");
    }
}
catch (CurlException failure)
{
    Console.WriteLine($"call failed, code {failure.Code} ({(int)failure.Code}): {failure.Message}");
    exitCode = 1;
}

Console.WriteLine($"service saw: {seenHeaders} / {seenBody}");
listener.Stop();
return exitCode;

static int FindFreePort()
{
    var probe = new TcpListener(IPAddress.Loopback, 0);
    probe.Start();
    int freePort = ((IPEndPoint)probe.LocalEndpoint).Port;
    probe.Stop();
    return freePort;
}

static byte[] Frame(byte[] payload, byte flags = 0) =>
    [flags, .. BitConverter.GetBytes(payload.Length).Reverse(), .. payload];

static byte[] Trailers(int status, string? message = null) =>
    Frame(Encoding.ASCII.GetBytes($"grpc-status: {status}\r\n" + (message is null ? "" : $"grpc-message: {message}\r\n")), 0x80);

static byte[] Greeting(string name)
{
    byte[] text = Encoding.UTF8.GetBytes($"Hello, {name}.");
    return [0x0A, (byte)text.Length, .. text];
}

async Task ServeUntilStopped()
{
    while (listener.IsListening)
    {
        HttpListenerContext context;
        try { context = await listener.GetContextAsync(); }
        catch (Exception) { return; }
        using var raw = new MemoryStream();
        await context.Request.InputStream.CopyToAsync(raw);
        byte[] received = raw.ToArray();
        seenHeaders = $"{context.Request.ContentType}, accept {context.Request.Headers["Accept"]}, x-grpc-web {context.Request.Headers["X-Grpc-Web"]}";
        seenBody = Convert.ToHexString(received);

        byte[] reply;
        context.Response.ContentType = GrpcWeb;
        string route = context.Request.Url!.AbsolutePath;
        if (route == "/greet.v1.Greeter/SayHello")
        {
            string name = received.Length > 7 ? Encoding.UTF8.GetString(received[7..]) : "";
            reply = name.Length == 0 ? Trailers(3, "name%20is%20required") : [.. Frame(Greeting(name)), .. Trailers(0)];
        }
        else if (route == "/broken/NoStatus")
        {
            reply = Frame(Greeting("nobody"));
        }
        else if (route == "/broken/Compressed")
        {
            reply = [.. Frame(Greeting("Ada"), 0x01), .. Trailers(0)];
        }
        else
        {
            context.Response.AddHeader("grpc-status", "12");
            context.Response.AddHeader("grpc-message", "unknown%20method");
            reply = [];
        }

        context.Response.ContentLength64 = reply.Length;
        context.Response.OutputStream.Write(reply);
        context.Response.Close();
    }
}
