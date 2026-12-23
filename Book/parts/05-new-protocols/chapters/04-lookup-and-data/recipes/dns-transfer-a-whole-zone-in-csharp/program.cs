// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Transfers a whole DNS zone from an in-process surl with Curl.Api: refused by default, served over TCP once
// --allow-zone-transfer is given, refused over UDP.
// Run: dotnet run program.cs [-- case]
//   (no argument)       allow transfers, ask over TCP, list the records
//   refused-by-default      no --allow-zone-transfer, over TCP
//   refused-by-default-udp  no --allow-zone-transfer, over UDP
//   refused-over-udp    allow transfers, ask over UDP
//   not-an-apex         allow transfers, ask over TCP for a name inside the zone
//   text-answer         allow transfers, read the dig-like text and not the JSON
//   no-incremental-type ask for IXFR
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text.Json;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "transfer";
bool areTransfersAllowed = !scenario.StartsWith("refused-by-default");

// The server: DNS on a free port of the loopback address, UDP and TCP on it. --allow-zone-transfer has no
// property, so it goes through AdditionalArguments in surl's own words.
var options = new SurlServerOptions { ListenUrls = { "dns://127.0.0.1:0" } };
if (areTransfersAllowed)
{
    options.AdditionalArguments.Add("--allow-zone-transfer");
}

await using SurlServer server = await SurlServer.StartAsync(options);
await server.Zones.AddZoneAsync("example.test", """
    $ORIGIN example.test.
    $TTL 300
    @    IN SOA  ns1.example.test. hostmaster.example.test. 1 3600 600 86400 300
    @    IN NS   ns1.example.test.
    @    IN MX   10 mail.example.test.
    mail IN A    192.0.2.25
    ns1  IN A    192.0.2.53
    """);

// The request: AXFR as the type, the transport and the JSON switch in Dns.
string name = scenario == "not-an-apex" ? "mail.example.test" : "example.test";
string type = scenario == "no-incremental-type" ? "IXFR" : "AXFR";
bool shouldAskOverUdp = scenario is "refused-by-default-udp" or "refused-over-udp";
string transport = shouldAskOverUdp ? "udp" : "tcp";
bool wantsTextAnswer = scenario == "text-answer";
var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{name}?type={type}")
{
    Dns = new CurlDnsOptions { Transport = transport, Json = !wantsTextAnswer },
};

await using CurlClient client = CurlClient.Create();
CurlResponse response;
try
{
    response = await client.SendAsync(request, CancellationToken.None);
}
catch (CurlException refused)
{
    Console.WriteLine($"curl exit {(int)refused.Code}: {refused.Message}");
    return 1;
}

await using Stream body = response.Body;
string answerText = await new StreamReader(body).ReadToEndAsync();

if (wantsTextAnswer)
{
    PrintTextAnswer(answerText);
    return 0;
}

PrintJsonAnswer(answerText);
return 0;

// The text form: a header line that counts the answers, then a tab-separated line per record.
static void PrintTextAnswer(string answerText)
{
    string[] lines = answerText.Split('\n');
    string flagsLine = lines.Single(line => line.StartsWith(";; flags:"));
    Console.WriteLine(flagsLine);

    string[] records = lines
        .SkipWhile(line => line != ";; ANSWER SECTION:")
        .Skip(1)
        .TakeWhile(line => line != "")
        .ToArray();
    string firstType = records[0].Split('\t')[3];
    string lastType = records[^1].Split('\t')[3];
    Console.WriteLine($"first: {firstType}, last: {lastType}");
}

// The JSON form: the status, then one entry per record.
static void PrintJsonAnswer(string answerJson)
{
    using JsonDocument answer = JsonDocument.Parse(answerJson);
    JsonElement[] records = answer.RootElement.GetProperty("answer").EnumerateArray().ToArray();
    JsonElement status = answer.RootElement.GetProperty("status");
    Console.WriteLine($"{status}: {records.Length} records");
    foreach (JsonElement record in records)
    {
        Console.WriteLine($"{record.GetProperty("name")} {record.GetProperty("type")}");
    }
}
