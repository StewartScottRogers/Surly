// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of a backup tool's upload against a full disk: an FTP server whose /backups folder is out of
// space, uploads into it and beside it, and a look at what the server kept.
// Run: dotnet run program.cs [-- <case>]
//   (none)     upload tonight's dump into /backups (the default)
//   append     append it to last night's dump
//   staging    upload it to /staging, which has space
//   subfolder  upload it to /backups/2026, a folder made on the way
//   old        upload it to /backups-old, beside /backups
//   fills      /staging fills up while the server runs, then has space again
//   closed     upload it to a server that takes no uploads at all
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Protocols;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "backups";
bool shouldTakeUploads = scenario != "closed";
byte[] tonightsDump = "pg_dump of 2026-11-20\n"u8.ToArray();

// The server: anonymous FTP, uploads on, last night's dump in /backups, and a full disk under /backups.
var options = new SurlServerOptions
{
    ListenUrls = { "ftp://127.0.0.1:0" },
    AllowAnonymous = true,
    AllowUploads = shouldTakeUploads,
    Faults = { SurlFault.OutOfSpace() with { Path = "/backups" } },
};
options.Files["backups/2026-11-19.dump"] = "pg_dump of 2026-11-19\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
await using CurlClient client = CurlClient.Create();

switch (scenario)
{
    case "append":
        await UploadAsync("backups/2026-11-19.dump", shouldAppend: true);
        break;
    case "staging":
        await UploadAsync("staging/2026-11-20.dump");
        break;
    case "subfolder":
        await UploadAsync("backups/2026/2026-11-20.dump");
        break;
    case "old":
        await UploadAsync("backups-old/2026-11-20.dump");
        break;
    case "fills":
        await UploadWhileStagingFillsAndEmptiesAsync();
        break;
    default:
        await UploadAsync("backups/2026-11-20.dump");
        break;
}

// The test's check: what the server holds, read from its store without a request.
string[] foldersToCheck = ["/backups", "/backups/2026", "/backups-old", "/staging"];
foreach (string folder in foldersToCheck)
{
    await PrintFolderAsync(folder);
}

return 0;

// The disk under /staging fills while the server runs, and is freed again.
async Task UploadWhileStagingFillsAndEmptiesAsync()
{
    await UploadAsync("staging/a.dump");
    string fullDiskFaultId = server.Faults.Add(SurlFault.OutOfSpace() with { Path = "/staging" });
    await UploadAsync("staging/b.dump");
    server.Faults.Remove(fullDiskFaultId);
    await UploadAsync("staging/b.dump");
}

async Task PrintFolderAsync(string folder)
{
    try
    {
        SurlFolderPage page = await server.Files.ListAsync(folder);
        IEnumerable<string> entryDescriptions = page.Entries.Select(DescribeEntry);
        Console.WriteLine($"{folder}: {string.Join(", ", entryDescriptions)}");
    }
    catch (SurlNotFoundException)
    {
        Console.WriteLine($"{folder}: none");
    }
}

static string DescribeEntry(SurlFolderEntry entry)
{
    if (entry.IsFolder)
    {
        return entry.Name + "/";
    }

    return $"{entry.Name} {entry.ByteCount} bytes";
}

// The backup tool's upload: a PUT with a body on an ftp:// URL is STOR (with Append, APPE).
async Task UploadAsync(string target, bool shouldAppend = false)
{
    var request = new CurlRequest(HttpMethod.Put, $"{server.BoundUrl}{target}")
    {
        Body = tonightsDump,
        Ftp = new CurlFtpOptions
        {
            Append = shouldAppend,
            CreateMissingDirectories = FtpCreateMissingDirectories.Create,
        },
    };

    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await response.Body.DisposeAsync();
        Console.WriteLine($"upload {target}: stored");
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"upload {target}: {failure.Code} ({failure.Message})");
    }
}
