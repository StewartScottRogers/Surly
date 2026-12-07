// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Runs an app that writes temporary files over FTP against an in-process Surl.Api server and checks, with the
// server's own Files.ListAsync, that it left none behind. The app is the Upload and Cleanup methods below.
// Run: dotnet run program.cs -- <case>
//   clean            the app deletes both temporary files, the check passes
//   kept             what the folder holds after a clean run
//   leaky-app        the app deletes only the first, and still finishes
//   leftover         the same app, then the check: it fails
//   delete-missing   a cleanup of a file the server does not have
//   client-listing   a server that does not allow listing: a client's listing
//   server-listing   the same server: its own listing
//   uploads-off      a server that takes no uploads: the app
//   nothing-written  the same server: the check
#:package Surly.Surl.Api@0.1.16
#:package Surly.Curl.Api@0.4.0-preview.13

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Protocols;
using Surl.Api;

string scenario = args[0];
bool shouldRefuseUploads = scenario is "uploads-off" or "nothing-written";
bool canClientsListFolders = scenario is not ("client-listing" or "server-listing");
string[] temporaryFileNames = ["a.tmp", "b.tmp"];

// The stand-in: no login, a folder work/ holding one file the app must not remove. A client can list a folder
// only when ListDirectories is set; the server's own Files.ListAsync needs no option.
var options = new SurlServerOptions
{
    ListenUrls = { "ftp://127.0.0.1:0" },
    AllowAnonymous = true,
    AllowUploads = !shouldRefuseUploads,
    ListDirectories = canClientsListFolders,
};
options.Files["work/keep.txt"] = Encoding.UTF8.GetBytes("kept\n");
await using SurlServer server = await SurlServer.StartAsync(options);
string workFolderUrl = $"{server.BoundUrl}work/";

try
{
    return await RunScenario();
}
catch (CurlException failure)
{
    Console.WriteLine($"refused: curl code {(int)failure.Code} {failure.Code}");
    return (int)failure.Code;
}

async Task<int> RunScenario()
{
    switch (scenario)
    {
        case "clean":
            await Upload();
            await Cleanup(temporaryFileNames);
            return await Check();
        case "kept":
            await Upload();
            await Cleanup(temporaryFileNames);
            Console.WriteLine($"folder holds: {string.Join(" ", await NamesInWorkFolder())}");
            return 0;
        case "leaky-app":
            await Upload();
            await Cleanup(["a.tmp"]);
            Console.WriteLine("app finished");
            return 0;
        case "leftover":
            await Upload();
            await Cleanup(["a.tmp"]);
            return await Check();
        case "delete-missing":
            await Cleanup(["gone.tmp"]);
            return 0;
        case "server-listing":
            Console.WriteLine($"server lists: {string.Join(" ", await NamesInWorkFolder())}");
            return 0;
        case "client-listing":
            await ListWorkFolderAsClient();
            return 0;
        case "uploads-off":
            await Upload();
            return 0;
        default:
            return await Check();
    }
}

// The app: writes two temporary files with an FTP upload each, as it does while it works.
async Task Upload()
{
    await using CurlClient client = CurlClient.Create();
    foreach (string fileName in temporaryFileNames)
    {
        var upload = new CurlRequest(HttpMethod.Put, workFolderUrl + fileName)
        {
            Body = CurlContent.FromBytes("scratch\n"u8.ToArray()),
        };
        await client.SendAsync(upload, CancellationToken.None);
    }
}

// The app: deletes the files it names. PostQuote is curl -Q with a leading dash, commands sent after the transfer,
// which is a listing of the folder, since a command needs a transfer to ride on. The commands run when the listing
// has been read to its end, and a refused one is thrown then, so the body is read.
async Task Cleanup(string[] fileNames)
{
    IEnumerable<string> deleteCommands = fileNames.Select(fileName => $"DELE {fileName}");
    var listing = new CurlRequest(HttpMethod.Get, workFolderUrl)
    {
        Ftp = new CurlFtpOptions { PostQuote = [.. deleteCommands] },
    };

    await using CurlClient client = CurlClient.Create();
    CurlResponse response = await client.SendAsync(listing, CancellationToken.None);
    await using Stream body = response.Body;
    await body.CopyToAsync(Stream.Null);
}

// A client's own listing of the folder, which the server refuses without ListDirectories.
async Task ListWorkFolderAsClient()
{
    await using CurlClient client = CurlClient.Create();
    var listing = new CurlRequest(HttpMethod.Get, workFolderUrl);
    await client.SendAsync(listing, CancellationToken.None);
}

// The names in the folder as the server's store holds them, with no client and no login.
async Task<string[]> NamesInWorkFolder()
{
    SurlFolderPage page = await server.Files.ListAsync("/work");
    return page.Entries
        .Select(entry => entry.Name)
        .Order(StringComparer.Ordinal)
        .ToArray();
}

// The check: fails, exit 1, naming every temporary file left.
async Task<int> Check()
{
    string[] fileNames = await NamesInWorkFolder();
    string[] leftoverFileNames = fileNames
        .Where(fileName => fileName.EndsWith(".tmp"))
        .ToArray();

    if (leftoverFileNames.Length > 0)
    {
        Console.WriteLine($"leftover: {string.Join(" ", leftoverFileNames)}");
        return 1;
    }

    Console.WriteLine("clean");
    return 0;
}
