// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Makes and removes folders on an in-process FTP server with MKD and RMD sent as quote commands, and prints the
// server's answer to each and the folders of its store afterwards.
// Run: dotnet run folders.cs -- SCENARIO
//   make            MKD reports
//   inside          MKD reports/2026, with reports there
//   exists          MKD reports, with reports there
//   missing-parent  MKD nowhere/new
//   remove          RMD archive, with archive there and empty
//   not-empty       RMD reports, with a file in it
//   delete-first    RMD, DELE and RMD, in that order, to empty reports and remove it
//   missing         RMD of a name that is a file
//   uploads-off     MKD on a server that accepts no uploads
//   uploads-off-rmd RMD on that server, of a folder with a file in it
//   no-login        MKD on a server that accepts no anonymous login
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Text;
using System.Text.RegularExpressions;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Protocols;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "make";
bool shouldSeedANote = scenario is "not-empty" or "delete-first" or "uploads-off-rmd";

var options = new SurlServerOptions
{
    ListenUrls = { "ftp://127.0.0.1:0" },
    AllowAnonymous = scenario != "no-login",
    AllowUploads = !scenario.StartsWith("uploads-off"),
    ListDirectories = true,
    RecordExchanges = true,
};
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
if (shouldSeedANote)
{
    options.Files["reports/note.txt"] = "a note\n"u8.ToArray();
}

await using SurlServer server = await SurlServer.StartAsync(options);

// The folders that are there at the start are made with MKD, as any client would, before the one that is tried.
string[] foldersMadeFirst = FoldersMadeFirstFor(scenario);
if (foldersMadeFirst.Length > 0)
{
    await SendQuotesAsync(foldersMadeFirst);
}

string[] commandsTried = CommandsTriedFor(scenario);
int exchangeOfTheTry = server.Exchanges.Count;
string outcome = await TryQuotesAsync(commandsTried);
string replies = await WaitForFolderRepliesAsync(exchangeOfTheTry);
string store = await DescribeStoreAsync("/");
Console.WriteLine($"{scenario}: {outcome}; {replies}; store: {store}");
return 0;

static string[] FoldersMadeFirstFor(string scenario) => scenario switch
{
    "inside" or "exists" => ["MKD reports"],
    "remove" => ["MKD archive"],
    "delete-first" => ["MKD reports/2026"],
    _ => [],
};

static string[] CommandsTriedFor(string scenario) => scenario switch
{
    "make" or "uploads-off" or "no-login" or "exists" => ["MKD reports"],
    "inside" => ["MKD reports/2026"],
    "missing-parent" => ["MKD nowhere/new"],
    "remove" => ["RMD archive"],
    "not-empty" or "uploads-off-rmd" => ["RMD reports"],
    "delete-first" => ["RMD reports/2026", "DELE reports/note.txt", "RMD reports"],
    "missing" => ["RMD hello.txt"],
    _ => throw new ArgumentException($"unknown scenario {scenario}"),
};

async Task<string> TryQuotesAsync(string[] commands)
{
    try
    {
        await SendQuotesAsync(commands);
        return "ok";
    }
    catch (CurlException failure)
    {
        return $"CurlException {(int)failure.Code} {failure.Code}";
    }
}

// A request for the root listing with the commands as quotes: curl -Q, which runs them before the transfer.
// A quote that the server refuses throws at once, a CurlException with code QuoteError, 21, as curl exits 21.
// A client of its own per request, so each request is an exchange of its own on the server.
async Task SendQuotesAsync(string[] commands)
{
    await using CurlClient client = CurlClient.Create();
    var request = new CurlRequest(HttpMethod.Get, server.BoundUrl.ToString())
    {
        Ftp = new CurlFtpOptions { Quote = commands },
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    await body.CopyToAsync(Stream.Null);
}

// The record can trail the client by a moment, so look again until the request's exchange holds a reply, for up to 10 s.
async Task<string> WaitForFolderRepliesAsync(int exchangeIndex)
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    string replies = FolderRepliesIn(exchangeIndex);
    while (replies.Length == 0 && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
        replies = FolderRepliesIn(exchangeIndex);
    }

    return replies;
}

// The server's replies that answer MKD, RMD or the login, from what it sent on the connection of one request.
string FolderRepliesIn(int exchangeIndex)
{
    bool isExchangeRecordedYet = server.Exchanges.Count > exchangeIndex;
    if (!isExchangeRecordedYet)
    {
        return "";
    }

    string sent = Encoding.ASCII.GetString(server.Exchanges[exchangeIndex].Sent);
    IEnumerable<string> folderReplies = sent
        .Split("\r\n")
        .Where(IsFolderReply);
    return string.Join(" | ", folderReplies);
}

// A 257 created, 250 Directory, 530 or 550 line.
static bool IsFolderReply(string line) =>
    Regex.IsMatch(line, "^(257 \".+\" created|250 Directory|530|550)");

// Every folder and file of the store below a path, folders with a slash after them.
async Task<string> DescribeStoreAsync(string folder)
{
    SurlFolderPage page = await server.Files.ListAsync(folder);
    IEnumerable<SurlFolderEntry> entriesInOrder = page.Entries.OrderBy(entry => entry.Name, StringComparer.Ordinal);
    var descriptions = new List<string>();
    foreach (SurlFolderEntry entry in entriesInOrder)
    {
        string path = folder.TrimEnd('/') + "/" + entry.Name;
        string relativePath = path[1..];
        descriptions.Add(entry.IsFolder ? relativePath + "/" : relativePath);
        if (entry.IsFolder)
        {
            string folderContents = await DescribeStoreAsync(path);
            AddUnlessEmpty(descriptions, folderContents);
        }
    }

    return string.Join(" ", descriptions);
}

static void AddUnlessEmpty(List<string> descriptions, string description)
{
    if (description.Length == 0)
    {
        return;
    }

    descriptions.Add(description);
}
