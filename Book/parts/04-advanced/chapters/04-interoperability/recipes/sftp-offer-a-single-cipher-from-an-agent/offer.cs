// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts a surl-mcp SFTP server with a narrowed cipher and MAC list, fetches a file through
// curl-mcp and reads the server's offer back from get_exchanges. The keys come from setup: in
// recipe.yml: host_key and client_key, each with a .pub half.
// Run: dotnet run offer.cs [-- narrowed|file|other-cipher|other-mac|default-offer|default-macs|two|unknown-cipher|unknown-mac|weak-cipher|weak-allowed]
#:package ModelContextProtocol.Core@2.4.0

using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "narrowed";
string[] algorithmArguments = AlgorithmArgumentsFor(scenario);

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it, and the key files lie in it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

string[] serverArguments = ["--hostkey", "host_key", "--authorized-keys", "alice:client_key.pub", .. algorithmArguments];
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "sftp://127.0.0.1:0" },
    ["arguments"] = serverArguments,
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});

// A refused option is a tool error carrying surl's own line.
if (started.IsError is true)
{
    Console.WriteLine("start_server refused: " + SurlRefusalLine(started));
    return 0;
}

JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string fileUrl = startedServer.GetProperty("bound_urls")[0].GetString()! + "hello.txt";

string fetchedText = await FetchFileAsync(fileUrl);

byte[] bytesTheServerSent = await BytesTheServerSentAsync(serverId);
List<string[]> nameLists = ReadKeyExchangeNameLists(bytesTheServerSent);
string[] ciphers = nameLists[2];
string[] macs = nameLists[4];

PrintWhatTheScenarioAsks(ciphers, macs, fetchedText);
return 0;

// The cipher and MAC options each scenario gives the server, as surl's own words.
string[] AlgorithmArgumentsFor(string scenarioName)
{
    return scenarioName switch
    {
        "narrowed" or "file" or "other-cipher" or "other-mac" => ["--ssh-ciphers", "aes256-ctr", "--ssh-macs", "hmac-sha2-256"],
        "two" => ["--ssh-ciphers", "aes256-ctr,aes128-ctr", "--ssh-macs", "hmac-sha2-256"],
        "unknown-cipher" => ["--ssh-ciphers", "bogus"],
        "unknown-mac" => ["--ssh-macs", "bogus"],
        "weak-cipher" => ["--ssh-ciphers", "aes128-cbc"],
        "weak-allowed" => ["--allow-weak-ssh-algorithms", "--ssh-ciphers", "aes128-cbc"],
        _ => [],
    };
}

async Task<McpClient> StartHostAsync(string command, string rootVariable)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = workingFolder },
    });
    return await McpClient.CreateAsync(transport);
}

string SurlRefusalLine(CallToolResult refusal)
{
    string message = refusal.Content.OfType<TextContentBlock>().First().Text;
    string refusalLine = message
        .Split('\n')
        .First(line => line.Contains("surl:") || line.Contains("--ssh"));
    return refusalLine.Trim();
}

// curl-mcp's curl tool logs in with the client key; -k skips the host key check.
async Task<string> FetchFileAsync(string url)
{
    CallToolResult fetched = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "-S", "-k", "-u", "alice:", "--key", "client_key", "--pubkey", "client_key.pub", url },
    });
    using JsonDocument answer = JsonDocument.Parse(fetched.Content.OfType<TextContentBlock>().Single().Text);
    JsonElement standardOutput = answer.RootElement.GetProperty("standardOutput");
    return standardOutput.GetProperty("content").GetString()!;
}

// get_exchanges: the server's key exchange message follows its version line, in the first sent chunks.
async Task<byte[]> BytesTheServerSentAsync(string recordedServerId)
{
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = recordedServerId });
    JsonElement firstExchange = recorded.StructuredContent!.Value.GetProperty("exchanges")[0];
    return firstExchange
        .GetProperty("chunks")
        .EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == "sent")
        .SelectMany(chunk => DecodeChunk(chunk))
        .ToArray();
}

byte[] DecodeChunk(JsonElement chunk)
{
    string data = chunk.GetProperty("data").GetString()!;
    bool isBase64 = chunk.GetProperty("encoding").GetString() == "base64";
    return isBase64 ? Convert.FromBase64String(data) : Encoding.Latin1.GetBytes(data);
}

// After the version line come a four-byte length, a padding length, message type 20 and a 16-byte
// cookie, then six name lists: key exchange, host key, ciphers each way, MACs each way.
List<string[]> ReadKeyExchangeNameLists(byte[] sentBytes)
{
    const int PacketHeaderAndCookieLength = 4 + 1 + 1 + 16;
    int position = Array.IndexOf(sentBytes, (byte)'\n') + 1 + PacketHeaderAndCookieLength;
    var nameLists = new List<string[]>();
    for (int listNumber = 0; listNumber < 6; listNumber++)
    {
        int length = BinaryPrimitives.ReadInt32BigEndian(sentBytes.AsSpan(position, 4));
        string commaSeparatedNames = Encoding.ASCII.GetString(sentBytes, position + 4, length);
        nameLists.Add(commaSeparatedNames.Split(','));
        position += 4 + length;
    }

    return nameLists;
}

void PrintWhatTheScenarioAsks(string[] offeredCiphers, string[] offeredMacs, string fileText)
{
    switch (scenario)
    {
        case "narrowed" or "two":
            Console.WriteLine($"ciphers: {string.Join(", ", offeredCiphers)}");
            Console.WriteLine($"MACs: {string.Join(", ", offeredMacs)}");
            break;
        case "file":
            Console.Write(fileText);
            break;
        case "other-cipher":
            Console.WriteLine($"offers aes128-ctr: {offeredCiphers.Contains("aes128-ctr")}");
            break;
        case "other-mac":
            Console.WriteLine($"offers hmac-sha2-512: {offeredMacs.Contains("hmac-sha2-512")}");
            break;
        case "default-macs":
            Console.WriteLine($"first MAC: {offeredMacs[0]}");
            break;
        case "default-offer":
            PrintDefaultOffer(offeredCiphers, offeredMacs);
            break;
        default:
            Console.WriteLine($"ciphers: {string.Join(", ", offeredCiphers)}");
            break;
    }
}

void PrintDefaultOffer(string[] offeredCiphers, string[] offeredMacs)
{
    bool offersMoreThanOneMac = offeredMacs.Length > 1;
    bool offersCbcCipher = offeredCiphers.Any(cipher => cipher.EndsWith("-cbc"));
    Console.WriteLine($"first cipher: {offeredCiphers[0]}");
    Console.WriteLine($"offers aes256-ctr as well: {offeredCiphers.Contains("aes256-ctr")}");
    Console.WriteLine($"offers more than one MAC: {offersMoreThanOneMac}");
    Console.WriteLine($"offers a CBC cipher: {offersCbcCipher}");
}
