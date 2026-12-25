// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Lists a folder of an in-process FTP server, uploads a file into it and lists it again.
// Run: dotnet run list-and-upload.cs [-- names|subfolder|missing|listings-off|uploads-off|no-login|login]
//   (no argument) list the root, upload notes.txt, list again, read it back from the store
//   names         list the root, names only, as curl -l does
//   subfolder     list a subfolder, named with its trailing slash
//   missing       upload into a folder that is not there, then again with folders created
//   listings-off  a server that does not answer listings
//   uploads-off   a server that accepts no uploads
//   no-login      a server that accepts no anonymous login
//   login         list the root and print the login the server received
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Protocols;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "list";

await using SurlServer server = await SurlServer.StartAsync(CreateServerOptions(scenario));
await using CurlClient client = CurlClient.Create();

try
{
    await RunScenarioAsync(scenario);
}
catch (CurlException failure)
{
    // The same numbers curl exits with: 9, 19, 25 or 67.
    Console.WriteLine($"{scenario}: CurlException {(int)failure.Code} {failure.Code}");
}

if (scenario == "list")
{
    await PrintStoredNotesAsync();
}

if (scenario == "missing")
{
    await UploadAsync("new/notes.txt", shouldCreateFolders: true);
    await PrintCreatedFolderAsync();
}

return 0;

static SurlServerOptions CreateServerOptions(string scenario)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "ftp://127.0.0.1:0" },
        AllowAnonymous = scenario != "no-login",
        AllowUploads = scenario != "uploads-off",
        ListDirectories = scenario != "listings-off",
        RecordExchanges = true,
    };
    options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
    options.Files["sub/a.txt"] = "a\n"u8.ToArray();
    options.Files[".hidden"] = "not for you\n"u8.ToArray();
    return options;
}

async Task RunScenarioAsync(string scenario)
{
    switch (scenario)
    {
        case "names":
            await ListFolderAsync("", isNamesOnly: true);
            break;
        case "subfolder":
            await ListFolderAsync("sub/");
            break;
        case "login":
            await ListFolderAsync("");
            await PrintReceivedLoginAsync();
            break;
        case "missing":
            await UploadAsync("new/notes.txt", shouldCreateFolders: false);
            break;
        default:
            await ListFolderAsync("");
            await UploadAsync("notes.txt", shouldCreateFolders: false);
            await ListFolderAsync("");
            break;
    }
}

// A GET on a folder URL, which ends in a slash, is the long listing, as curl without -l asks for it.
// With isNamesOnly, curl -l, each line is a name and is printed as it came.
async Task ListFolderAsync(string folder, bool isNamesOnly = false)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{folder}")
    {
        Ftp = new CurlFtpOptions { ListOnly = isNamesOnly },
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string listing = await new StreamReader(body).ReadToEndAsync();

    IEnumerable<string> lines = listing
        .Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.TrimEnd('\r'));
    IEnumerable<string> shownLines = isNamesOnly ? lines : lines.Select(DescribeLongListingLine);
    Console.WriteLine($"/{folder}: {string.Join(", ", shownLines)}");
}

// A long listing line is printed as its type letter, d for a folder, and its name, the last word.
static string DescribeLongListingLine(string line)
{
    char typeLetter = line[0];
    string name = line[(line.LastIndexOf(' ') + 1)..];
    return $"{typeLetter} {name}";
}

// curl -T: a PUT with a body stores the file, with --ftp-create-dirs when asked.
async Task UploadAsync(string path, bool shouldCreateFolders)
{
    FtpCreateMissingDirectories folderCreation = shouldCreateFolders
        ? FtpCreateMissingDirectories.Create
        : FtpCreateMissingDirectories.None;
    var request = new CurlRequest(HttpMethod.Put, $"{server.BoundUrl}{path}")
    {
        Body = "uploaded by curl\n"u8.ToArray(),
        Ftp = new CurlFtpOptions { CreateMissingDirectories = folderCreation },
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    await body.CopyToAsync(Stream.Null);
    Console.WriteLine($"uploaded /{path}");
}

// The record can trail the client by a moment: look again until it holds the login, for up to 10 s.
async Task PrintReceivedLoginAsync()
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (!ReceivedLoginLines().Any() && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
    }

    Console.WriteLine($"received: {string.Join(", ", ReceivedLoginLines())}");
}

IEnumerable<string> ReceivedLoginLines()
{
    return ReceivedControlLines().Where(line => line.StartsWith("USER "));
}

// What the server received on the control connection, line by line.
IEnumerable<string> ReceivedControlLines()
{
    string controlConnection = Encoding.ASCII.GetString(server.Exchanges[0].Received);
    return controlConnection.Split("\r\n");
}

async Task PrintStoredNotesAsync()
{
    SurlFileContents stored = await server.Files.ReadAsync("/notes.txt");
    Console.Write($"store: {Encoding.UTF8.GetString(stored.Bytes.Span)}");
}

async Task PrintCreatedFolderAsync()
{
    SurlFolderPage page = await server.Files.ListAsync("/new");
    IEnumerable<string> names = page.Entries.Select(entry => entry.Name);
    Console.WriteLine($"created: {string.Join(" ", names)}");
}
