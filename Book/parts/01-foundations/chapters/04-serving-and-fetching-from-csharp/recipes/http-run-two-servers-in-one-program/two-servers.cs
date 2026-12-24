// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Two independent Surl.Api servers in one program, standing in for two services, each with its
// own files and its own free port; one client asks each for both services' files.
// Run: dotnet run two-servers.cs [-- same-port]
//   (no argument) start both on port 0 and fetch from each
//   same-port     start the second on the address and port the first one bound
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;
using Surl.Api;

// Two services: each server gets its own options, its own files and a free port.
var ordersOptions = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
ordersOptions.Files["orders.json"] = """{"orders":3}"""u8.ToArray();
var stockOptions = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
stockOptions.Files["stock.json"] = """{"items":12}"""u8.ToArray();

SurlServer orders = await SurlServer.StartAsync(ordersOptions);
if (args is ["same-port"])
{
    await TryStartOnTheSamePortAsync(orders);
    Console.WriteLine($"orders stopped: {await orders.StopAsync()}");
    return 0;
}

SurlServer stock = await SurlServer.StartAsync(stockOptions);
Console.WriteLine($"orders on {orders.BoundUrl}");
Console.WriteLine($"stock on {stock.BoundUrl}");
bool hasTwoPorts = orders.BoundUrl.Port != stock.BoundUrl.Port;
Console.WriteLine(hasTwoPorts ? "two ports" : "one port");

// One client for both: each server answers only for its own files.
await using (CurlClient client = CurlClient.Create())
{
    (string Name, SurlServer Server)[] services = [("orders", orders), ("stock", stock)];
    string[] paths = ["orders.json", "stock.json"];
    foreach ((string serviceName, SurlServer service) in services)
    {
        foreach (string path in paths)
        {
            await FetchAndPrintAsync(client, serviceName, service, path);
        }
    }
}

// Each stops on its own, with its own exit code.
Console.WriteLine($"orders stopped: {await orders.StopAsync()}");
Console.WriteLine($"stock stopped: {await stock.StopAsync()}");
return 0;

// A fixed port is how two servers collide: the second cannot bind the first one's.
static async Task TryStartOnTheSamePortAsync(SurlServer first)
{
    var clashingOptions = new SurlServerOptions { ListenUrls = { first.BoundUrl.ToString() } };
    try
    {
        await using SurlServer second = await SurlServer.StartAsync(clashingOptions);
    }
    catch (SurlServerStartException refused)
    {
        Console.WriteLine($"second server refused: {refused.ExitCode}");
    }
}

static async Task FetchAndPrintAsync(CurlClient client, string serviceName, SurlServer service, string path)
{
    var request = new CurlRequest(HttpMethod.Get, $"{service.BoundUrl}{path}");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    var reader = new StreamReader(body);
    // surl's 404 body, "404 Not Found", ends in a newline; trim it to keep one line a request.
    string text = (await reader.ReadToEndAsync()).TrimEnd('\n');
    Console.WriteLine($"{serviceName} /{path}: {response.StatusCode} {text}");
}
