// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# file-based app: `dotnet run program.cs -- NAME`. Package versions are the book's pins.
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string name = args.Length > 0 ? args[0] : "k51name";
string ipnsAddress = $"ipns://{name}/note.txt";

// Two gateways, in-process: the first holds the first edition, the second holds the changed content.
await using SurlServer firstGateway = await StartGatewayAsync("first edition\n");
await using SurlServer secondGateway = await StartGatewayAsync("second edition\n");

await using CurlClient client = CurlClient.Create();

// First, ask Curl.Api for the ipns:// address itself.
try
{
    await client.SendAsync(new CurlRequest(HttpMethod.Get, ipnsAddress), CancellationToken.None);
    Console.WriteLine("ipns:// accepted");
}
catch (CurlException refusal)
{
    Console.WriteLine($"refused: {refusal.Code}: {refusal.Message}");
}

// Then do the rewrite curl does on the console: gateway, then /ipns/, then the name and path.
await PrintThroughGatewayAsync("first", firstGateway);
await PrintThroughGatewayAsync("second", secondGateway);
return 0;

static async Task<SurlServer> StartGatewayAsync(string noteContent)
{
    SurlServerOptions options = new() { ListenUrls = { "http://127.0.0.1:0" } };
    options.Files["ipns/k51name/note.txt"] = System.Text.Encoding.UTF8.GetBytes(noteContent);
    return await SurlServer.StartAsync(options);
}

async Task PrintThroughGatewayAsync(string label, SurlServer gateway)
{
    string gatewayAddress = $"{gateway.BoundUrl.ToString().TrimEnd('/')}/ipns/{name}/note.txt";
    CurlResponse response = await client.SendAsync(
        new CurlRequest(HttpMethod.Get, gatewayAddress), CancellationToken.None);
    await using Stream body = response.Body;
    string content = await new StreamReader(body).ReadToEndAsync();

    Console.WriteLine($"{label}: {(int)response.StatusCode} {content.TrimEnd()}");
}
