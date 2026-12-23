// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of moving a client from FTP to SFTP: one in-process server serves both from one store, each
// client fetches the same report, and the copies and the server's log are compared.
// Run: dotnet run move.cs [-- listing|missing|password|pin|wrong-pin|cutover]
//   (no argument) the report over both protocols, compared, and the logins the server recorded
//   listing       the folder's names over both
//   missing       a file that is not there, over both
//   password      a wrong password, over both
//   pin           SFTP pinned to the server's host key
//   wrong-pin     SFTP pinned to a fingerprint that is not the server's
//   cutover       a server that refuses plaintext passwords: FTP is refused, SFTP is served
// host_key and host_key.pub come from setup: in recipe.yml.
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Security.Cryptography;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Network;
using Surl.Api;
using Surl.Output;

const string RightPassword = "s3cret";
const string WrongPassword = "wrong";

string scenario = args.Length > 0 ? args[0] : "move";

// The report: 3,000 bytes that repeat from run to run, so a copy that differs by one byte is caught.
byte[] report = new byte[3000];
new Random(7).NextBytes(report);

// The server: both listeners, one store, one account. The old client's password crosses the wire in
// clear, so FTP needs AllowPlaintextAuthentication, which "cutover" leaves out.
bool shouldAllowPlaintextPasswords = scenario != "cutover";
var serverLog = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "ftp://127.0.0.1:0", "sftp://127.0.0.1:0" },
    Accounts = { new SurlAccount("alice", RightPassword) },
    AllowPlaintextAuthentication = shouldAllowPlaintextPasswords,
    ListDirectories = true,
    Log = serverLog,
    LogLevel = LogLevel.Verbose,
};
options.HostKeyFiles.Add("host_key");
options.Files["report.bin"] = report;
options.Files["notes.txt"] = "release notes\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
string ftpRoot = server.BoundUrls[0].ToString();
string sftpRoot = server.BoundUrls[1].ToString();
await using CurlClient client = CurlClient.Create();

string serversHostKeyPin = ReadHostKeyPin("host_key.pub");
string strangersHostKeyPin = new string('A', 43);

switch (scenario)
{
    case "move":
        await CompareTheTwoCopiesAsync();
        break;
    case "listing":
        Console.WriteLine($"ftp: {await ListNamesAsync(ftpRoot)}");
        Console.WriteLine($"sftp: {await ListNamesAsync(sftpRoot)}");
        break;
    case "missing":
        await FetchAsync("ftp", ftpRoot + "nope.bin", RightPassword, hostKeyPin: null);
        await FetchAsync("sftp", sftpRoot + "nope.bin", RightPassword, hostKeyPin: null);
        break;
    case "password":
        await FetchAsync("ftp", ftpRoot + "report.bin", WrongPassword, hostKeyPin: null);
        await FetchAsync("sftp", sftpRoot + "report.bin", WrongPassword, hostKeyPin: null);
        break;
    case "pin":
        byte[]? pinnedCopy = await FetchAsync("pinned sftp", sftpRoot + "report.bin", RightPassword, serversHostKeyPin);
        ReportWhetherIdenticalToTheServers(pinnedCopy!);
        break;
    case "wrong-pin":
        await FetchAsync("pinned sftp", sftpRoot + "report.bin", RightPassword, strangersHostKeyPin);
        break;
    case "cutover":
        await FetchAsync("ftp", ftpRoot + "report.bin", RightPassword, hostKeyPin: null);
        byte[]? sftpCopy = await FetchAsync("sftp", sftpRoot + "report.bin", RightPassword, hostKeyPin: null);
        ReportWhetherIdenticalToTheServers(sftpCopy!);
        break;
}

return 0;

// The report over both protocols, compared with each other and with the server's, then the logins
// the server's log recorded for each.
async Task CompareTheTwoCopiesAsync()
{
    byte[]? ftpCopy = await FetchAsync("over ftp", ftpRoot + "report.bin", RightPassword, hostKeyPin: null);
    byte[]? sftpCopy = await FetchAsync("over sftp", sftpRoot + "report.bin", RightPassword, hostKeyPin: null);

    bool areCopiesIdentical = ftpCopy!.AsSpan().SequenceEqual(sftpCopy);
    bool isFtpCopyTheServers = ftpCopy.AsSpan().SequenceEqual(report);
    if (areCopiesIdentical && isFtpCopyTheServers)
    {
        Console.WriteLine("the two copies are identical to each other and to the server's");
    }
    else
    {
        Console.WriteLine("the copies DIFFER");
    }

    string[] logLines = serverLog.ToString().Split('\n');
    int ftpLogins = logLines.Count(line => line.Contains("Login accepted: ftp alice"));
    int sftpLogins = logLines.Count(line => line.Contains("Login accepted: password alice"));
    Console.WriteLine($"ftp logins recorded: {ftpLogins}");
    Console.WriteLine($"sftp logins recorded: {sftpLogins}");
}

void ReportWhetherIdenticalToTheServers(byte[] copy)
{
    bool isIdentical = copy.AsSpan().SequenceEqual(report);
    Console.WriteLine(isIdentical ? "identical to the server's" : "DIFFERENT from the server's");
}

// The pin: the SHA-256 of the host key's blob, in base64 without padding, as ssh-keygen -l writes it.
static string ReadHostKeyPin(string publicKeyFile)
{
    string base64Blob = File.ReadAllText(publicKeyFile).Split(' ')[1];
    byte[] blob = Convert.FromBase64String(base64Blob);
    return Convert.ToBase64String(SHA256.HashData(blob)).TrimEnd('=');
}

// One fetch: the bytes, or null with the code that refused it. A hostKeyPin of null skips the host key
// check (curl -k), which is for a key you made yourself; a pin checks it.
async Task<byte[]?> FetchAsync(string label, string url, string password, string? hostKeyPin)
{
    var request = new CurlRequest(HttpMethod.Get, url)
    {
        Authentication = new CurlAuthenticationOptions { UserName = "alice", Password = password },
        Tls = new CurlTlsOptions { Origin = new CurlTlsPeerOptions { VerifyPeer = false } },
        Ssh = hostKeyPin is null ? null : new CurlSshOptions { HostPublicKeySha256 = hostKeyPin },
    };
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        using var copy = new MemoryStream();
        await body.CopyToAsync(copy);
        Console.WriteLine($"{label}: {copy.Length} bytes");
        return copy.ToArray();
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{label}: {(int)failure.Code} {failure.Code}");
        return null;
    }
}

// The names of the root folder: the long listing's last word on each line, in order.
async Task<string> ListNamesAsync(string folderUrl)
{
    var request = new CurlRequest(HttpMethod.Get, folderUrl)
    {
        Authentication = new CurlAuthenticationOptions { UserName = "alice", Password = RightPassword },
        Tls = new CurlTlsOptions { Origin = new CurlTlsPeerOptions { VerifyPeer = false } },
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string longListing = await new StreamReader(body).ReadToEndAsync();

    IEnumerable<string> names = longListing
        .Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.TrimEnd('\r'))
        .Select(LastWord);
    return string.Join(" ", names);
}

static string LastWord(string line)
{
    int lastSpace = line.LastIndexOf(' ');
    return line[(lastSpace + 1)..];
}
