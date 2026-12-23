// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Three tests share one in-process surl and each wants its own answer for api.example.test: the first
// the old address, the second the new one, the third no zone at all. Between tests the program resets
// the server, which drops the zone, and seeds the next; the client asks with Curl.Api over DNS.
// Run: dotnet run change-answers.cs [-- case]
//   (no argument)  three tests, a reset and a fresh zone between them
//   no-reset       the second test adds its zone without a reset first
//   list           the zones the server holds before and after a reset
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text.RegularExpressions;
using Curl.Api;
using Surl.Api;

const string ServiceName = "api.example.test";
const string OldAddress = "192.0.2.10";
const string NewAddress = "192.0.2.20";

string scenario = args.Length > 0 ? args[0] : "tests";

// One DNS server for every test, on a free port of the loopback address; no zone yet.
var serverOptions = new SurlServerOptions { ListenUrls = { "dns://127.0.0.1:0" } };
await using SurlServer server = await SurlServer.StartAsync(serverOptions);
await using CurlClient client = CurlClient.Create();

switch (scenario)
{
    case "no-reset":
        return await RunWithoutResetAsync();
    case "list":
        await ListZonesAroundResetAsync();
        return 0;
    default:
        await RunThreeTestsAsync();
        return 0;
}

async Task RunThreeTestsAsync()
{
    // Test 1: the service at its old address.
    await SeedZoneAsync(OldAddress);
    Console.WriteLine($"test 1: {await LookUpAsync(ServiceName)}");

    // Test 2: the service moved; the zone is replaced by a reset and a new seed.
    await server.ResetAsync();
    await SeedZoneAsync(NewAddress);
    Console.WriteLine($"test 2: {await LookUpAsync(ServiceName)}");

    // Test 3: the name must not resolve at all; a reset alone leaves no zone.
    await server.ResetAsync();
    Console.WriteLine($"test 3: {await LookUpAsync(ServiceName)}");
}

async Task<int> RunWithoutResetAsync()
{
    await SeedZoneAsync(OldAddress);
    Console.WriteLine($"test 1: {await LookUpAsync(ServiceName)}");
    try
    {
        await SeedZoneAsync(NewAddress);
    }
    catch (SurlSeedRefusedException refused)
    {
        Console.WriteLine($"test 2 seed refused: {refused.Store} {refused.Refusal}");
        Console.WriteLine($"test 2: {await LookUpAsync(ServiceName)}");
        return 1;
    }

    return 0;
}

async Task ListZonesAroundResetAsync()
{
    await SeedZoneAsync(OldAddress);
    IReadOnlyList<string> zonesBeforeReset = await server.Zones.ListAsync();
    Console.WriteLine($"zones: {string.Join(" ", zonesBeforeReset)}");

    await server.ResetAsync();
    IReadOnlyList<string> zonesAfterReset = await server.Zones.ListAsync();
    Console.WriteLine($"after ResetAsync: {zonesAfterReset.Count} zones");
}

// The zone a test wants: api.example.test at the address it names.
Task SeedZoneAsync(string address)
{
    string zoneText = $"""
        $ORIGIN example.test.
        $TTL 300
        @   IN SOA ns1.example.test. hostmaster.example.test. 1 3600 600 86400 300
        @   IN NS  ns1.example.test.
        api IN A   {address}
        """;
    return server.Zones.AddZoneAsync("example.test", zoneText);
}

// One A lookup over UDP: the status from the header line and the address from the answer line, if any.
async Task<string> LookUpAsync(string name)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{name}?type=A");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string answerText = await new StreamReader(body).ReadToEndAsync();

    string status = Regex.Match(answerText, @"status: (\w+)").Groups[1].Value;
    Match addressRecord = Regex.Match(answerText, @"\tA\t(\S+)");
    if (!addressRecord.Success)
    {
        return status;
    }

    return $"{status} {addressRecord.Groups[1].Value}";
}
