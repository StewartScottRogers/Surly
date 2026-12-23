// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Seeds a DNS zone into an in-process surl with Surl.Api, looks up MX, TXT and AAAA records with Curl.Api,
// and writes each answer as one line of JSON.
// Run: dotnet run program.cs [-- case]
//   (no argument)    look up MX, TXT and AAAA in the zone
//   outside-the-zone look up a name no zone holds
//   no-such-type     look up a type the name has no record of
//   no-zone          look up in a server that was given no zone
//   read-back        read the seeded zone back as master-file text
//   second-zone      seed a second zone for the same apex
//   no-dns-server    seed a zone into a server with only an HTTP listener
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Curl.Api;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "answers";

// The server: DNS on a free port of the loopback address (UDP and TCP), or HTTP in the one case that has no DNS.
bool hasDnsServer = scenario != "no-dns-server";
string listenUrl = hasDnsServer ? "dns://127.0.0.1:0" : "http://127.0.0.1:0";
var options = new SurlServerOptions { ListenUrls = { listenUrl } };
await using SurlServer server = await SurlServer.StartAsync(options);

// The zone, as the master-file text a zone file holds.
const string Zone = """
    $ORIGIN example.test.
    $TTL 300
    @    IN SOA  ns1.example.test. hostmaster.example.test. 1 3600 600 86400 300
    @    IN NS   ns1.example.test.
    @    IN MX   10 mail.example.test.
    @    IN MX   20 mail2.example.test.
    @    IN TXT  "v=spf1 mx -all" "second string"
    @    IN AAAA 2001:db8::25
    mail IN A    192.0.2.25
    """;

bool shouldSeedZone = scenario != "no-zone";
if (shouldSeedZone)
{
    bool wasSeeded = await TrySeedZoneAsync();
    if (!wasSeeded)
    {
        return 1;
    }
}

if (scenario == "read-back")
{
    Console.Write(await server.Zones.ReadAsync("example.test"));
    return 0;
}

// Relaxed escaping keeps the quotes of a TXT string readable.
var readableJson = new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// The client: one dns:// request per lookup; the answer arrives as dig-like text.
await using CurlClient client = CurlClient.Create();
(string Name, string Type)[] lookups = scenario switch
{
    "outside-the-zone" => [("nope.invalid", "A")],
    "no-such-type" => [("example.test", "SRV")],
    "no-zone" => [("example.test", "MX")],
    _ => [("example.test", "MX"), ("example.test", "TXT"), ("example.test", "AAAA")],
};

foreach ((string name, string type) in lookups)
{
    string answerText = await LookupAsync(name, type);
    string status = Regex.Match(answerText, @"status: (\w+)").Groups[1].Value;
    JsonArray answers = AnswersOf(answerText);

    var answerAsJson = new JsonObject
    {
        ["name"] = name,
        ["type"] = type,
        ["status"] = status,
        ["answers"] = answers,
    };
    Console.WriteLine(answerAsJson.ToJsonString(readableJson));
}

return 0;

async Task<bool> TrySeedZoneAsync()
{
    try
    {
        await server.Zones.AddZoneAsync("example.test", Zone);
        if (scenario == "second-zone")
        {
            await server.Zones.AddZoneAsync("example.test", Zone);
        }

        return true;
    }
    catch (SurlSeedRefusedException refused)
    {
        Console.WriteLine($"seed refused: {refused.Store} {refused.Refusal}");
        return false;
    }
}

async Task<string> LookupAsync(string name, string type)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{name}?type={type}");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    return await new StreamReader(body).ReadToEndAsync();
}

// Curl.Api has no --dns-json, so the program reads the text: one entry per line of the answer
// section, whose fields are separated by tabs.
static JsonArray AnswersOf(string answerText)
{
    var answers = new JsonArray();
    bool isInAnswerSection = false;
    foreach (string line in answerText.Split('\n'))
    {
        bool isSectionHeader = line.StartsWith(";; ");
        if (isSectionHeader)
        {
            isInAnswerSection = line == ";; ANSWER SECTION:";
            continue;
        }

        string[] fields = line.Split('\t');
        bool isAnswerRecord = isInAnswerSection && fields.Length == 5;
        if (isAnswerRecord)
        {
            answers.Add((JsonNode)new JsonObject { ["ttl"] = int.Parse(fields[1]), ["data"] = fields[4] });
        }
    }

    return answers;
}
