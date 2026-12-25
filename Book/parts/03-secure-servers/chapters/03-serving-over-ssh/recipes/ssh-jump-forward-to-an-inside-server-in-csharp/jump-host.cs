// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Surl.Api is an SSH jump host that forwards, and Curl.Api fetches from a server behind it. The
// server's events say what was forwarded, for whom, and what was refused.
// Run: dotnet run jump-host.cs -- <case>
//   forward     fetch from the inside server through the jump host (the default)
//   unlisted    ask for a server the jump host does not list
//   listed      ask for the server it lists, which does not exist here
//   off         the same as forward, on a jump host that does not allow forwarding
//   list-alone  a jump host with a list and AllowTcpForwarding left off
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Protocols;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "forward";

var insideOptions = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
insideOptions.Files["hello.txt"] = "hello from the inside\n"u8.ToArray();
await using SurlServer insideServer = await SurlServer.StartAsync(insideOptions);

// The jump host: one account, the key ssh-keygen made, and what a login may connect to. Loopback
// needs no entry in the list. A server elsewhere needs its address there, and its name if clients use it.
var jumpOptions = new SurlServerOptions
{
    ListenUrls = { "sftp://127.0.0.1:0" },
    Accounts = { new SurlAccount("alice", "s3cret") },
    HostKeyFiles = { "jump_key" },
    RecordExchanges = true,
    AllowTcpForwarding = scenario is not ("off" or "list-alone"),
    TcpForwardingDestinations = scenario is "off" ? [] : ["files.test:80", "192.0.2.10:80"],
};

try
{
    await using SurlServer jumpHost = await SurlServer.StartAsync(jumpOptions);
    string insideUrl = scenario switch
    {
        "unlisted" => "http://192.0.2.11/",
        "listed" => "http://files.test/",
        _ => $"{insideServer.BoundUrl}hello.txt",
    };
    Console.WriteLine(await FetchThroughAsync(jumpHost, insideUrl));
    await PrintForwardingAsync(jumpHost, insideServer);
}
catch (SurlServerStartException refusal)
{
    Console.WriteLine($"not started, {(int)refusal.ExitCode}: {refusal.Message}");
}

return 0;

static async Task<string> FetchThroughAsync(SurlServer jumpHost, string insideUrl)
{
    string jumpAddress = jumpHost.BoundUrl.Authority;
    string knownHostsFile = WriteKnownHostsFile(jumpHost.BoundUrl.Port);
    var request = new CurlRequest(HttpMethod.Get, insideUrl)
    {
        ExtensionOptions = [new("ssh-jump", $"alice:s3cret@{jumpAddress}")],
        Ssh = new CurlSshOptions { KnownHostsFile = knownHostsFile },
    };
    await using CurlClient client = CurlClient.Create();
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string text = await new StreamReader(body).ReadToEndAsync();
        return $"{(int)response.StatusCode}, {text.TrimEnd()}";
    }
    catch (CurlException failure)
    {
        return $"CurlException {(int)failure.Code} {failure.Code}";
    }
    finally
    {
        File.Delete(knownHostsFile);
    }
}

// One line in OpenSSH's form: [address]:port, then the type and key from jump_key.pub.
static string WriteKnownHostsFile(int jumpPort)
{
    string[] typeAndKey = File.ReadAllText("jump_key.pub").Split(' ');
    string path = Path.Combine(Path.GetTempPath(), $"surly_known_hosts_{Environment.ProcessId}");
    File.WriteAllText(path, $"[127.0.0.1]:{jumpPort} {typeAndKey[0]} {typeAndKey[1]}\n");
    return path;
}

// Once the connection has ended, the first event of its channel says whether that was opened or refused.
static async Task PrintForwardingAsync(SurlServer jumpHost, SurlServer insideServer)
{
    var connectionEnded = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded };
    await jumpHost.WaitForEventAsync(connectionEnded, TimeSpan.FromSeconds(10), CancellationToken.None);

    SshForwardedChannelEvent? channel = jumpHost
        .FindEvents(new SurlEventQuery { Kind = SurlEventKind.SshForwardedChannel })
        .OfType<SshForwardedChannelEvent>()
        .FirstOrDefault();
    if (channel is null)
    {
        Console.WriteLine("no channel was considered");
        return;
    }

    string target = channel.Target.Replace(insideServer.BoundUrl.Authority, "the inside server");
    string reason = channel.ReasonCode is null ? "" : $", reason {channel.ReasonCode}";
    Console.WriteLine($"{channel.Account} to {target}: {channel.Phase}{reason}");
}
