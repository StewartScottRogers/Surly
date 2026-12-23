// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test that a pinned SFTP host key survives restarts, and that a changed key is refused.
// Run: dotnet run program.cs -- <scenario>
//   kept       three starts with host_key; fetch with the pin after each
//   rekeyed    one start with other_key; fetch with host_key's pin
//   throwaway  two starts with a throwaway key; compare the keys served
//   nokey      a start with no host key at all
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Protocols;
using Surl.Api;
using Surl.Output;

string scenario = args[0];

string pin = PinFromPublicKeyFile("host_key.pub");
await using CurlClient client = CurlClient.Create();

try
{
    return scenario switch
    {
        "kept" => await RestartWithKeptKeyAsync(),
        "rekeyed" => await StartWithChangedKeyAsync(),
        "throwaway" => await RestartWithThrowawayKeysAsync(),
        _ => await StartWithNoHostKeyAsync(),
    };
}
catch (SurlServerStartException refusal)
{
    Console.WriteLine($"server refused to start: {(int)refusal.ExitCode} {refusal.ExitCode}");
    Console.WriteLine(refusal.Lines[0]);
    return (int)refusal.ExitCode;
}

// The pin, made once from host_key.pub before any server runs: the SHA-256 of the key's blob,
// in base64 without padding, as ssh-keygen -l writes it (curl --hostpubsha256).
string PinFromPublicKeyFile(string publicKeyFile)
{
    string encodedKeyBlob = File.ReadAllText(publicKeyFile).Split(' ')[1];
    byte[] keyBlob = Convert.FromBase64String(encodedKeyBlob);
    byte[] fingerprint = SHA256.HashData(keyBlob);
    return Convert.ToBase64String(fingerprint).TrimEnd('=');
}

async Task<int> RestartWithKeptKeyAsync()
{
    var servedFingerprints = new List<string>();
    for (int start = 1; start <= 3; start++)
    {
        var log = new StringWriter();
        string fetched = await StartAndFetchAsync("host_key", log);
        Console.WriteLine($"start {start}: {fetched}");
        servedFingerprints.Add(ServedFingerprint(log));
    }

    bool wasOneKeyServed = servedFingerprints.Distinct().Count() == 1;
    Console.WriteLine(wasOneKeyServed ? "one key served" : "keys differ");
    return 0;
}

async Task<int> StartWithChangedKeyAsync()
{
    var log = new StringWriter();
    Console.WriteLine(await StartAndFetchAsync("other_key", log));
    string logText = log.ToString();
    bool wasKeyExchangeLogged = logText.Contains("SSH negotiated kex");
    bool wasLoginRequestLogged = logText.Contains("login request");
    Console.WriteLine($"key exchange logged: {wasKeyExchangeLogged}, login request logged: {wasLoginRequestLogged}");
    return 1;
}

async Task<int> RestartWithThrowawayKeysAsync()
{
    var firstLog = new StringWriter();
    var secondLog = new StringWriter();
    await StartAndFetchAsync(null, firstLog);
    await StartAndFetchAsync(null, secondLog);
    string firstLogLine = firstLog.ToString().Split('\n')[0].TrimEnd('\r');
    Console.WriteLine(firstLogLine);
    bool isSameKey = ServedFingerprint(firstLog) == ServedFingerprint(secondLog);
    Console.WriteLine(isSameKey ? "same key" : "a different key after the restart");
    return 0;
}

async Task<int> StartWithNoHostKeyAsync()
{
    var options = new SurlServerOptions { ListenUrls = { "sftp://127.0.0.1:0" } };
    await using SurlServer server = await SurlServer.StartAsync(options);
    return 0;
}

// One start of the server, with its verbose log kept, and one fetch with the pin.
// No key file means a throwaway key.
async Task<string> StartAndFetchAsync(string? keyFile, StringWriter log)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "sftp://127.0.0.1:0" },
        Accounts = { new SurlAccount("alice", "s3cret") },
        ThrowawayHostKey = keyFile is null,
        Log = TextWriter.Synchronized(log),
        LogLevel = LogLevel.Verbose,
    };
    if (keyFile is not null)
    {
        options.HostKeyFiles.Add(keyFile);
    }

    options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
    await using SurlServer server = await SurlServer.StartAsync(options);
    return await FetchWithPinAsync($"{server.BoundUrl}hello.txt");
}

async Task<string> FetchWithPinAsync(string url)
{
    var request = new CurlRequest(HttpMethod.Get, url)
    {
        Authentication = new CurlAuthenticationOptions { UserName = "alice", Password = "s3cret" },
        Ssh = new CurlSshOptions { HostPublicKeySha256 = pin },
    };
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string text = await new StreamReader(body).ReadToEndAsync();
        return text.TrimEnd();
    }
    catch (CurlException refusal)
    {
        return $"refused: {refusal.Code}";
    }
}

// The fingerprint a start's log says it served.
string ServedFingerprint(StringWriter log)
{
    Match servedKeyLine = Regex.Match(log.ToString(), @"Serving SSH host key \S+ --hostpubsha256 (\S+)");
    return servedKeyLine.Groups[1].Value;
}
