// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# file-based app: `dotnet run offer.cs -- SCENARIO`. The keys come from setup: in recipe.yml:
// host_key and client_key, each with a .pub half.
//   narrowed (the default), file, other-cipher, other-mac, default-offer, default-macs, two, unknown-cipher, unknown-mac, weak-cipher, weak-allowed
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Buffers.Binary;
using System.Text;
using Curl.Api;
using Curl.Api.Options.Protocols;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "narrowed";

var options = new SurlServerOptions { ListenUrls = { "sftp://127.0.0.1:0" }, RecordExchanges = true };
options.HostKeyFiles.Add("host_key");
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
string[] serverArguments = ["--authorized-keys", "alice:client_key.pub", .. AlgorithmArgumentsFor(scenario)];
foreach (string word in serverArguments)
{
    options.AdditionalArguments.Add(word);
}

// A refused option is an exception at start, with surl's own line first.
SurlServer server;
try
{
    server = await SurlServer.StartAsync(options);
}
catch (SurlServerStartException refusal)
{
    Console.WriteLine($"{refusal.ExitCode}: {refusal.Lines[0]}");
    return 0;
}

await using (server)
{
    // Curl.Api logs in with the client key and fetches the file; the exchange it makes holds the server's offer.
    string fetchedText = await FetchFileAsAliceAsync(server.BoundUrl);

    byte[] bytesTheServerSent = server.Exchanges.First().Sent;
    List<string[]> nameLists = ReadKeyExchangeNameLists(bytesTheServerSent);
    string[] ciphers = nameLists[2];
    string[] macs = nameLists[4];

    PrintWhatTheScenarioAsks(ciphers, macs, fetchedText);
}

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

async Task<string> FetchFileAsAliceAsync(Uri boundUrl)
{
    string urlWithUser = boundUrl.ToString().Replace("sftp://", "sftp://alice@");
    var request = new CurlRequest(HttpMethod.Get, $"{urlWithUser}hello.txt")
    {
        Ssh = new CurlSshOptions
        {
            PrivateKeyFile = "client_key",
            PublicKeyFile = "client_key.pub",
            AuthenticationTypes = SshAuthenticationTypes.PublicKey,
        },
        Tls = new CurlTlsOptions { Origin = new CurlTlsPeerOptions { VerifyPeer = false } },
    };
    await using CurlClient client = CurlClient.Create();
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    return await new StreamReader(body).ReadToEndAsync();
}

// The server's key exchange message follows its version line: a length, a padding length, message type 20 and a
// 16-byte cookie, then name lists: key exchange, host key, ciphers each way, MACs each way.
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
