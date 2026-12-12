// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Builds a request from one operation of library.yaml, an OpenAPI 3 description, with
// CurlRequest.FromOpenApi, sends it to a stand-in API inside this program, and prints what the
// stand-in received. The stand-in is an HttpListener, because Surl.Api has no OpenAPI server.
// Run: dotnet run program.cs [-- get-book | find-books | add-book | delete-book | relative-server | missing-required | unknown-operation]
#:package Surly.Curl.Api@0.4.0-preview.22

using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Curl.Api;
using Curl.Api.Errors;

string scenario = args.Length == 0 ? "get-book" : args[0];

var readableJson = new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

int port = FindFreePort();
using var listener = new HttpListener();
listener.Prefixes.Add($"http://127.0.0.1:{port}/");
listener.Start();
_ = Task.Run(ServeUntilStopped);
string server = $"http://127.0.0.1:{port}/v1";

CurlRequest request;
try
{
    request = scenario switch
    {
        "find-books" => CurlRequest.FromOpenApi("library.yaml", "findBooks", server,
            [new("author", "Ann Lee"), new("tag", "net"), new("tag", "http"), new("X-Request-Id", "7"), new("session", "abc")]),
        "add-book" => CurlRequest.FromOpenApi("library.yaml", "addBook", server,
            [new("title", "Surly Servers"), new("year", "2026"), new("inPrint", "true")]),
        "delete-book" => CurlRequest.FromOpenApi("library.yaml", "deleteBook", server, [new("id", "3")]),
        "relative-server" => CurlRequest.FromOpenApi("library.yaml", "getBook", null, [new("id", "1")]),
        "missing-required" => CurlRequest.FromOpenApi("library.yaml", "findBooks", server),
        "unknown-operation" => CurlRequest.FromOpenApi("library.yaml", "nope", server),
        _ => CurlRequest.FromOpenApi("library.yaml", "getBook", server, [new("id", "1")]),
    };
}
catch (CurlException refusal)
{
    // The console's refusal: its exit code and the text it prints after "curl: ".
    Console.WriteLine($"refused: {(int)refusal.Code} {refusal.Message}");
    listener.Stop();
    return 0;
}

Console.WriteLine($"built: {request.Method} {request.Url.Replace($":{port}", ":PORT")}");

await using CurlClient client = CurlClient.Create();
CurlResponse response = await client.SendAsync(request, CancellationToken.None);
await using Stream body = response.Body;
Console.WriteLine($"status: {response.StatusCode}");
Console.Write($"received: {await new StreamReader(body).ReadToEndAsync()}");

listener.Stop();
return 0;

static int FindFreePort()
{
    var probe = new TcpListener(IPAddress.Loopback, 0);
    probe.Start();
    int freePort = ((IPEndPoint)probe.LocalEndpoint).Port;
    probe.Stop();
    return freePort;
}

// The stand-in API: it answers every request with one JSON line describing the request it got.
async Task ServeUntilStopped()
{
    while (listener.IsListening)
    {
        HttpListenerContext context;
        try { context = await listener.GetContextAsync(); }
        catch (Exception) { return; }

        using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
        string requestBody = await reader.ReadToEndAsync();
        var description = new JsonObject
        {
            ["method"] = context.Request.HttpMethod,
            ["path"] = context.Request.RawUrl,
            ["xRequestId"] = context.Request.Headers["X-Request-Id"],
            ["cookie"] = context.Request.Headers["Cookie"],
            ["contentType"] = context.Request.ContentType,
            ["body"] = requestBody.Length == 0 ? null : requestBody,
        };
        context.Response.ContentType = "application/json";
        context.Response.OutputStream.Write(Encoding.UTF8.GetBytes(description.ToJsonString(readableJson) + "\n"));
        context.Response.Close();
    }
}
