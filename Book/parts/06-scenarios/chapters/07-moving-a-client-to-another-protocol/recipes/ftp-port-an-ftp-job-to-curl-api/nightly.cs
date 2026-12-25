// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A nightly FTP download, ported from FtpWebRequest to Curl.Api, and the test that proves the port: both
// jobs run against one in-process stand-in, and what each wrote is compared with the server's files.
// Run: dotnet run nightly.cs [-- listing|missing|password|commands|plaintext]
//   (no argument) both jobs list /out and download every file; the copies are compared
//   listing       the names each job found
//   missing       each job asked for a file that is not there
//   password      each job with a wrong password
//   commands      what each job sent the server, from the recorded exchanges
//   plaintext     a stand-in left at its default, which refuses a password in clear
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Net;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

#pragma warning disable SYSLIB0014 // FtpWebRequest is obsolete: it is the code being ported away from.

const string RightPassword = "s3cret";
const string WrongPassword = "wrong";

string scenario = args.Length > 0 ? args[0] : "jobs";

// The stand-in: the night's three files under /out, one account. The job's password crosses the wire
// in clear, as it does against the real server, so AllowPlaintextAuthentication is on but for "plaintext".
byte[] scan = new byte[5000];
new Random(11).NextBytes(scan);
var serverFiles = new Dictionary<string, byte[]>
{
    ["orders.csv"] = "id,total\r\n1,40\r\n2,75\r\n"u8.ToArray(),
    ["refunds.csv"] = "id,total\r\n7,-15\r\n"u8.ToArray(),
    ["scan.bin"] = scan,
};
bool shouldAllowPlaintextPasswords = scenario != "plaintext";
var options = new SurlServerOptions
{
    ListenUrls = { "ftp://127.0.0.1:0" },
    Accounts = { new SurlAccount("nightly", RightPassword) },
    AllowPlaintextAuthentication = shouldAllowPlaintextPasswords,
    ListDirectories = true,
    RecordExchanges = true,
};
foreach ((string name, byte[] bytes) in serverFiles)
{
    options.Files[$"out/{name}"] = bytes;
}

await using SurlServer server = await SurlServer.StartAsync(options);
string outFolderUrl = $"{server.BoundUrl}out/";
await using CurlClient client = CurlClient.Create();

switch (scenario)
{
    case "jobs":
        ReportCopies("old job", await RunOldJobAsync("old", RightPassword));
        ReportCopies("new job", await RunNewJobAsync("new", RightPassword));
        break;
    case "listing":
        Console.WriteLine($"old job lists: {string.Join(" ", await ListWithOldApiAsync(RightPassword))}");
        Console.WriteLine($"new job lists: {string.Join(" ", await ListWithCurlApiAsync(RightPassword))}");
        break;
    case "missing":
        await ReportFailureAsync("old job", () => DownloadWithOldApiAsync("missing.csv", RightPassword));
        await ReportFailureAsync("new job", () => DownloadWithCurlApiAsync("missing.csv", RightPassword));
        break;
    case "password":
        await ReportFailureAsync("old job", () => ListWithOldApiAsync(WrongPassword));
        await ReportFailureAsync("new job", () => ListWithCurlApiAsync(WrongPassword));
        break;
    case "plaintext":
        await ReportFailureAsync("old job", () => ListWithOldApiAsync(RightPassword));
        await ReportFailureAsync("new job", () => ListWithCurlApiAsync(RightPassword));
        break;
    case "commands":
        await CompareCommandsSentAsync();
        break;
}

return 0;

// The old job: list the folder, then download each file, all with FtpWebRequest.
async Task<string> RunOldJobAsync(string intoFolder, string password)
{
    Directory.CreateDirectory(intoFolder);
    foreach (string name in await ListWithOldApiAsync(password))
    {
        byte[] bytes = await DownloadWithOldApiAsync(name, password);
        await File.WriteAllBytesAsync(Path.Combine(intoFolder, name), bytes);
    }

    return intoFolder;
}

async Task<List<string>> ListWithOldApiAsync(string password)
{
    FtpWebRequest request = CreateOldRequest(outFolderUrl, WebRequestMethods.Ftp.ListDirectory, password);
    using var response = (FtpWebResponse)await request.GetResponseAsync();
    string listing = await new StreamReader(response.GetResponseStream()).ReadToEndAsync();
    return listing
        .Split("\r\n", StringSplitOptions.RemoveEmptyEntries)
        .ToList();
}

async Task<byte[]> DownloadWithOldApiAsync(string name, string password)
{
    FtpWebRequest request = CreateOldRequest(outFolderUrl + name, WebRequestMethods.Ftp.DownloadFile, password);
    using var response = (FtpWebResponse)await request.GetResponseAsync();
    using var copy = new MemoryStream();
    await response.GetResponseStream().CopyToAsync(copy);
    return copy.ToArray();
}

FtpWebRequest CreateOldRequest(string url, string method, string password)
{
    var request = (FtpWebRequest)WebRequest.Create(url);
    request.Method = method;
    request.Credentials = new NetworkCredential("nightly", password);
    request.UseBinary = true;
    request.UsePassive = true;
    return request;
}

// The new job: the same steps with Curl.Api, through one CurlClient, so one control connection.
async Task<string> RunNewJobAsync(string intoFolder, string password)
{
    Directory.CreateDirectory(intoFolder);
    foreach (string name in await ListWithCurlApiAsync(password))
    {
        byte[] bytes = await DownloadWithCurlApiAsync(name, password);
        await File.WriteAllBytesAsync(Path.Combine(intoFolder, name), bytes);
    }

    return intoFolder;
}

// A GET on a folder URL is the long listing; the name is the last word of each line.
async Task<List<string>> ListWithCurlApiAsync(string password)
{
    byte[] folderBytes = await DownloadWithCurlApiAsync("", password);
    string longListing = Encoding.UTF8.GetString(folderBytes);
    return longListing
        .Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.TrimEnd('\r'))
        .Select(LastWord)
        .ToList();
}

static string LastWord(string line)
{
    int lastSpace = line.LastIndexOf(' ');
    return line[(lastSpace + 1)..];
}

async Task<byte[]> DownloadWithCurlApiAsync(string name, string password)
{
    var request = new CurlRequest(HttpMethod.Get, outFolderUrl + name)
    {
        Authentication = new CurlAuthenticationOptions { UserName = "nightly", Password = password },
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    using var copy = new MemoryStream();
    await body.CopyToAsync(copy);
    return copy.ToArray();
}

// The test: every file the job wrote against the server's bytes.
void ReportCopies(string job, string intoFolder)
{
    string[] namesWritten = Directory
        .GetFiles(intoFolder)
        .Select(Path.GetFileName)
        .Order()
        .ToArray()!;
    bool hasEveryServerFile = namesWritten.SequenceEqual(serverFiles.Keys.Order());
    bool isEveryCopyIdentical = hasEveryServerFile && namesWritten.All(name => IsCopyIdentical(intoFolder, name));
    string verdict = isEveryCopyIdentical ? "identical to the server's" : "DIFFERENT from the server's";
    Console.WriteLine($"{job}: {namesWritten.Length} files, {verdict}");
}

bool IsCopyIdentical(string intoFolder, string name)
{
    byte[] copy = File.ReadAllBytes(Path.Combine(intoFolder, name));
    return copy.AsSpan().SequenceEqual(serverFiles[name]);
}

// A step that should fail: how each API says so.
async Task ReportFailureAsync(string job, Func<Task> step)
{
    try
    {
        await step();
        Console.WriteLine($"{job}: no failure");
    }
    catch (WebException failure) when (failure.Response is FtpWebResponse ftpResponse)
    {
        Console.WriteLine($"{job}: WebException, {(int)ftpResponse.StatusCode} {ftpResponse.StatusCode}");
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{job}: CurlException, {(int)failure.Code} {failure.Code}");
    }
}

// Both jobs against the one server; the exchanges recorded before the new job starts are the old job's.
async Task CompareCommandsSentAsync()
{
    await RunOldJobAsync("old", RightPassword);
    int oldJobExchangeCount = server.Exchanges.Count;
    await RunNewJobAsync("new", RightPassword);
    ReportCommands("old job", server.Exchanges.Take(oldJobExchangeCount));
    ReportCommands("new job", server.Exchanges.Skip(oldJobExchangeCount));
}

// The commands one job sent, from the control connections the server recorded: how many connections,
// and the distinct command words in the order first sent.
void ReportCommands(string job, IEnumerable<SurlExchangeRecord> exchanges)
{
    List<SurlExchangeRecord> connections = exchanges.ToList();
    IEnumerable<string> commandWords = connections
        .SelectMany(connection => Encoding.ASCII.GetString(connection.Received).Split("\r\n", StringSplitOptions.RemoveEmptyEntries))
        .Select(line => line.Split(' ')[0])
        .Where(word => word.All(char.IsUpper))
        .Distinct();
    Console.WriteLine($"{job}: {connections.Count} connection(s), {string.Join(" ", commandWords)}");
}
