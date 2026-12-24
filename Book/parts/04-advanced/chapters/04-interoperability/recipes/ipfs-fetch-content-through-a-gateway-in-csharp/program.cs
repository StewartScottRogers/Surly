// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# file-based app: `dotnet run program.cs -- CONTENT-IDENTIFIER`. Package versions are the book's pins.
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string contentIdentifier = args.Length > 0 ? args[0] : "bafyexamplecontent";
string ipfsAddress = $"ipfs://{contentIdentifier}";

// The gateway, in-process: Surl.Api serves what is under ipfs/ at /ipfs/.
SurlServerOptions gatewayOptions = new() { ListenUrls = { "http://127.0.0.1:0" } };
gatewayOptions.Files["ipfs/bafyexamplecontent"] = "hello from the gateway\n"u8.ToArray();
await using SurlServer gateway = await SurlServer.StartAsync(gatewayOptions);

await using CurlClient client = CurlClient.Create();

// First, ask Curl.Api for the ipfs:// address itself.
try
{
    await client.SendAsync(new CurlRequest(HttpMethod.Get, ipfsAddress), CancellationToken.None);
    Console.WriteLine("ipfs:// accepted");
}
catch (CurlException refusal)
{
    Console.WriteLine($"refused: {refusal.Code}: {refusal.Message}");
}

// Then do the rewrite curl does on the console: gateway, then /ipfs/, then the identifier.
string gatewayAddress = $"{gateway.BoundUrl.ToString().TrimEnd('/')}/ipfs/{contentIdentifier}";
CurlResponse response = await client.SendAsync(
    new CurlRequest(HttpMethod.Get, gatewayAddress), CancellationToken.None);
await using Stream body = response.Body;
string content = await new StreamReader(body).ReadToEndAsync();

Console.WriteLine($"status: {(int)response.StatusCode}");
Console.Write(content);
return 0;
