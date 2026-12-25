// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Hosts a CoAP server that holds one resource, changes it as a device would, and prints the answer
// and what the server then holds.
// Run: dotnet run program.cs -- <case>
//   put            replace the resource (the default)
//   create         PUT a resource that does not exist
//   post           POST to the resource
//   delete         delete the resource
//   no-uploads     the same PUT, to a server without AllowUploads
//   no-anonymous   the same PUT, to a server without AllowAnonymous
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "put";

var options = new SurlServerOptions
{
    ListenUrls = { "coap://127.0.0.1:0" },
    AllowAnonymous = scenario != "no-anonymous",
    AllowUploads = scenario != "no-uploads",
};
options.Files["thermostat.txt"] = "setpoint=68"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);

// The device under test. Put your own CoAP client in its place.
string resource = scenario == "create" ? "fan.txt" : "thermostat.txt";
string url = $"{server.BoundUrl}{resource}";
CurlRequest change = scenario switch
{
    "create" => new CurlRequest(HttpMethod.Put, url) { Body = CurlContent.FromBytes("speed=2"u8.ToArray()) },
    "post" => new CurlRequest(HttpMethod.Post, url) { Body = CurlContent.FromBytes(";fan=on"u8.ToArray()) },
    "delete" => new CurlRequest(HttpMethod.Delete, url),
    _ => new CurlRequest(HttpMethod.Put, url) { Body = CurlContent.FromBytes("setpoint=70"u8.ToArray()) },
};
await using CurlClient client = CurlClient.Create();
CurlResponse response = await client.SendAsync(change, CancellationToken.None);
await response.Body.DisposeAsync();

// A CoAP response code, such as 2.04, is the name of the first header; StatusCode is for HTTP.
Console.WriteLine($"{change.Method} answered {response.Headers.First().Key}");
Console.WriteLine($"the server holds: {await ReadFromTheServerAsync()}");
return 0;

// Reads the store itself, so a second CoAP request cannot hide what the first one did.
async Task<string> ReadFromTheServerAsync()
{
    try
    {
        SurlFileContents file = await server.Files.ReadAsync($"/{resource}");
        return Encoding.UTF8.GetString(file.Bytes.Span);
    }
    catch (SurlNotFoundException)
    {
        return "nothing";
    }
}
