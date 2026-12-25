// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Uploads a report into a dated folder path that does not exist yet, on an in-process FTP server, and lists
// each folder from the server's store.
// Run: dotnet run make-folders.cs [-- without|commands|uploads-off|no-login]
//   (no argument) the upload with folder creation on, and the store listed level by level
//   without       the same upload with it left off
//   commands      two uploads into another new folder, and the commands the server received
//   uploads-off   a server that accepts no uploads, with folder creation on
//   no-login      a server that accepts no anonymous login
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Protocols;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "create";

var options = new SurlServerOptions
{
    ListenUrls = { "ftp://127.0.0.1:0" },
    AllowAnonymous = scenario != "no-login",
    AllowUploads = scenario != "uploads-off",
    RecordExchanges = true,
};
options.Files["2026/old.txt"] = "already here\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);

// One client for the whole run, so every request is on one control connection and one exchange.
await using CurlClient client = CurlClient.Create();

try
{
    switch (scenario)
    {
        case "create":
            await UploadAndListEachLevelAsync();
            break;
        case "commands":
            await UploadTwiceAndShowCommandsAsync();
            break;
        default:
            await UploadReportAsync("2026/11/12/report.txt", shouldCreateFolders: scenario != "without");
            break;
    }
}
catch (CurlException failure)
{
    Console.WriteLine($"{scenario}: CurlException {(int)failure.Code} {failure.Code}");
    await ListFolderAsync("/");
}

return 0;

async Task UploadAndListEachLevelAsync()
{
    await UploadReportAsync("2026/11/12/report.txt", shouldCreateFolders: true);
    string[] eachLevel = ["/", "/2026", "/2026/11", "/2026/11/12"];
    foreach (string folder in eachLevel)
    {
        await ListFolderAsync(folder);
    }
}

async Task UploadTwiceAndShowCommandsAsync()
{
    await UploadReportAsync("2026/11/13/report.txt", shouldCreateFolders: true);
    await UploadReportAsync("2026/11/13/report.txt", shouldCreateFolders: true);
    string[] commands = await WaitForFolderAndStoreCommandsAsync(expectedUploads: 2);
    Console.WriteLine($"commands: {string.Join(", ", commands)}");
}

// One upload: curl -T, with --ftp-create-dirs when asked, which is CreateMissingDirectories.Create.
async Task UploadReportAsync(string path, bool shouldCreateFolders)
{
    FtpCreateMissingDirectories folderCreation = shouldCreateFolders
        ? FtpCreateMissingDirectories.Create
        : FtpCreateMissingDirectories.None;
    var request = new CurlRequest(HttpMethod.Put, $"{server.BoundUrl}{path}")
    {
        Body = "totals\n"u8.ToArray(),
        Ftp = new CurlFtpOptions { CreateMissingDirectories = folderCreation },
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    await body.CopyToAsync(Stream.Null);
}

// One folder of the server's store, names in order, a folder's with a slash after it.
async Task ListFolderAsync(string folder)
{
    SurlFolderPage page = await server.Files.ListAsync(folder);
    IEnumerable<string> names = page.Entries.Select(NameWithFolderSlash);
    Console.WriteLine($"{folder}: {string.Join(" ", names)}");
}

static string NameWithFolderSlash(SurlFolderEntry entry) =>
    entry.IsFolder ? entry.Name + "/" : entry.Name;

// The record can trail the client by a moment, so look again until it holds a STOR per upload, for up to 10 s.
async Task<string[]> WaitForFolderAndStoreCommandsAsync(int expectedUploads)
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    string[] commands = RecordedFolderAndStoreCommands();
    while (CountOfStores(commands) < expectedUploads && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
        commands = RecordedFolderAndStoreCommands();
    }

    return commands;
}

// The commands that make folders or store files, with the names they carried.
string[] RecordedFolderAndStoreCommands()
{
    string received = Encoding.ASCII.GetString(server.Exchanges[0].Received);
    return received
        .Split("\r\n")
        .Where(line => line.StartsWith("MKD ") || line.StartsWith("STOR "))
        .ToArray();
}

static int CountOfStores(string[] commands) =>
    commands.Count(command => command.StartsWith("STOR "));
