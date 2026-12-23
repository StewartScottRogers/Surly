// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Asks Curl.Api to reach an inside server through a Surl.Api SSH server acting as the jump host,
// and shows which of the three steps (the key, the login, the forward) stops it.
// Run: dotnet run program.cs -- <scenario>
//   refused         the right key and login: the jump host refuses the forward
//   reason          the text of that refusal, and its RFC 4254 reason code
//   inside-is-up    the inside server fetched directly, without the jump host
//   unknown-key     a known-hosts file that does not hold the jump host's key
//   wrong-password  a wrong password for the jump host
//   user-required   a jump host with no user in front of the host
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Protocols;
using Surl.Api;

string scenario = args[0];

await using SurlServer jumpHost = await StartJumpHostAsync();
await using SurlServer insideServer = await StartInsideServerAsync();
await using CurlClient client = CurlClient.Create();

string jumpHostAddress = jumpHost.BoundUrl.Authority;
string knownHostsFile = WriteKnownHostsFile(jumpHostAddress, "host_key.pub");
string insideUrl = $"{insideServer.BoundUrl}hello.txt";

switch (scenario)
{
    case "refused":
        Console.WriteLine($"refused: {await FailureOfAsync(JumpRequest(knownHostsFile, $"alice:s3cret@{jumpHostAddress}"))}");
        break;
    case "reason":
        CurlException refusal = await CatchAsync(JumpRequest(knownHostsFile, $"alice:s3cret@{jumpHostAddress}"));
        Console.WriteLine($"names the jump host: {refusal.Message.Contains("SSH jump host alice@127.0.0.1:")}");
        Console.WriteLine($"says it refused: {refusal.Message.Contains("the jump host refused to connect to 127.0.0.1 port ")}");
        Console.WriteLine($"reason code 1: {refusal.Message.Contains("(RFC 4254 reason code 1)")}");
        break;
    case "inside-is-up":
        CurlResponse direct = await client.SendAsync(new CurlRequest(HttpMethod.Get, insideUrl), CancellationToken.None);
        Console.WriteLine($"direct: {await ReadTextAsync(direct)}");
        break;
    case "unknown-key":
        string emptyFile = Path.Combine(Path.GetTempPath(), $"empty_known_hosts_{Environment.ProcessId}");
        File.WriteAllText(emptyFile, "");
        Console.WriteLine($"unknown key: {await FailureOfAsync(JumpRequest(emptyFile, $"alice:s3cret@{jumpHostAddress}"))}");
        break;
    case "wrong-password":
        Console.WriteLine($"wrong password: {await FailureOfAsync(JumpRequest(knownHostsFile, $"alice:wrong@{jumpHostAddress}"))}");
        break;
    case "user-required":
        Console.WriteLine($"user required: {await FailureOfAsync(JumpRequest(knownHostsFile, jumpHostAddress))}");
        break;
    default:
        Console.Error.WriteLine($"unknown scenario: {scenario}");
        return 2;
}

return 0;

// The bastion: an SSH File Transfer Protocol server with one account and the host key from host_key.
// It serves no files of its own; it is there to be passed through.
static async Task<SurlServer> StartJumpHostAsync()
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "sftp://127.0.0.1:0" },
        Accounts = { new SurlAccount("alice", "s3cret") },
    };
    options.HostKeyFiles.Add("host_key");
    return await SurlServer.StartAsync(options);
}

// The server behind the bastion: plain HTTP with one file.
static async Task<SurlServer> StartInsideServerAsync()
{
    var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
    SurlServer server = await SurlServer.StartAsync(options);
    await server.Files.PutAsync("/hello.txt", "hello from the inside\n"u8.ToArray(), CancellationToken.None);
    return server;
}

// A known-hosts file with one line: the jump host's [address]:port, then the key type and public key
// from host_key.pub, in OpenSSH's form.
static string WriteKnownHostsFile(string jumpHostAddress, string publicKeyFile)
{
    string[] typeAndKey = File.ReadAllText(publicKeyFile).Split(' ');
    string path = Path.Combine(Path.GetTempPath(), $"known_hosts_{Environment.ProcessId}");
    File.WriteAllText(path, $"[{jumpHostAddress.Replace(":", "]:")} {typeAndKey[0]} {typeAndKey[1]}\n");
    return path;
}

// A GET of the inside server, sent through the jump host. --ssh-jump is an extension option, so it is
// set by its command-line name; the known-hosts file is the one --knownhosts names.
CurlRequest JumpRequest(string knownHosts, string jumpHostValue)
{
    return new CurlRequest(HttpMethod.Get, insideUrl)
    {
        ExtensionOptions = [new("ssh-jump", jumpHostValue)],
        Ssh = new CurlSshOptions { KnownHostsFile = knownHosts },
    };
}

async Task<CurlException> CatchAsync(CurlRequest request)
{
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await ReadTextAsync(response);
    }
    catch (CurlException failure)
    {
        return failure;
    }

    throw new InvalidOperationException("The request was expected to fail.");
}

async Task<string> FailureOfAsync(CurlRequest request)
{
    CurlException failure = await CatchAsync(request);
    return $"CurlException {(int)failure.Code} {failure.Code}";
}

static async Task<string> ReadTextAsync(CurlResponse response)
{
    await using Stream body = response.Body;
    using var bytes = new MemoryStream();
    await body.CopyToAsync(bytes);
    return Encoding.UTF8.GetString(bytes.ToArray()).TrimEnd();
}
