// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Renames and deletes files on an in-process FTP server by sending FTP commands with Curl.Api, and checks
// the server's store afterwards.
// Run: dotnet run rename-and-delete.cs [-- delete|taken|missing|uploads-off|no-login]
//   (no argument) rename draft.txt to final.txt, the replies, the folder listing and the store
//   delete        a delete sent before the listing, and a delete sent after it
//   taken         a rename onto a name that is taken
//   missing       a rename of, and a delete of, a file that is not there, and a rename with no source
//   uploads-off   a server that accepts no uploads
//   no-login      a server that accepts no anonymous login
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "rename";

var options = new SurlServerOptions
{
    ListenUrls = { "ftp://127.0.0.1:0" },
    AllowAnonymous = scenario != "no-login",
    AllowUploads = scenario != "uploads-off",
    ListDirectories = true,
};
options.Files["draft.txt"] = "draft.txt\n"u8.ToArray();
options.Files["scratch.txt"] = "scratch.txt\n"u8.ToArray();
options.Files["keep.txt"] = "keep me\n"u8.ToArray();
options.Files["taken.txt"] = "taken.txt\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);

try
{
    switch (scenario)
    {
        case "rename":
            await RenameDraftAndShowRepliesAsync();
            break;
        case "delete":
            await DeleteBeforeAndAfterTheListingAsync();
            break;
        case "taken":
            await RenameOntoATakenNameAsync();
            break;
        case "missing":
            await TryCommandsOnMissingFilesAsync();
            break;
        default:
            await ListFolderAsync(new CurlFtpOptions { Quote = ["RNFR draft.txt", "RNTO final.txt"] });
            break;
    }
}
catch (CurlException failure)
{
    Console.WriteLine($"{scenario}: CurlException {(int)failure.Code} {failure.Code}");
    await ShowStoreAsync();
}

return 0;

async Task RenameDraftAndShowRepliesAsync()
{
    // Quote is curl -Q: commands sent before the transfer, which here is a listing of the folder.
    string[] replyLines = await ListFolderAsync(new CurlFtpOptions { Quote = ["RNFR draft.txt", "RNTO final.txt"] });
    IEnumerable<string> renameReplies = replyLines.Where(line => line.StartsWith("350 ") || line.StartsWith("250 "));
    Console.WriteLine($"replies: {string.Join(", ", renameReplies)}");
    await ShowStoreAsync();
}

async Task DeleteBeforeAndAfterTheListingAsync()
{
    await ListFolderAsync(new CurlFtpOptions { Quote = ["DELE scratch.txt"] });
    // PostQuote is curl -Q with a leading dash: sent after the transfer.
    await ListFolderAsync(new CurlFtpOptions { PostQuote = ["DELE draft.txt"] });
    await ShowStoreAsync();
}

async Task RenameOntoATakenNameAsync()
{
    await ListFolderAsync(new CurlFtpOptions { Quote = ["RNFR keep.txt", "RNTO taken.txt"] });
    SurlFileContents taken = await server.Files.ReadAsync("/taken.txt");
    string text = Encoding.UTF8.GetString(taken.Bytes.Span);
    string textWithLineEndsShown = text.Replace("\n", "\\n");
    Console.WriteLine($"taken.txt: {textWithLineEndsShown}");
    await ShowStoreAsync();
}

async Task TryCommandsOnMissingFilesAsync()
{
    string[][] commandsForMissingFiles =
    [
        ["RNFR nothere.txt", "RNTO y.txt"],
        ["DELE nothere.txt"],
        ["RNTO z.txt"],
    ];
    foreach (string[] commands in commandsForMissingFiles)
    {
        await TryQuotesAsync(commands);
    }
}

async Task TryQuotesAsync(string[] commands)
{
    try
    {
        await ListFolderAsync(new CurlFtpOptions { Quote = commands });
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{commands[0]}: CurlException {(int)failure.Code} {failure.Code}");
    }
}

// One request for the folder, so there is a transfer for the commands to come before or after, with the
// FTP settings given. Prints the names in the listing the server sent, and returns every reply line.
async Task<string[]> ListFolderAsync(CurlFtpOptions ftp)
{
    // A client of its own, so each request has a control connection of its own.
    await using CurlClient client = CurlClient.Create();
    var request = new CurlRequest(HttpMethod.Get, server.BoundUrl.ToString()) { Ftp = ftp };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string listing = await new StreamReader(body).ReadToEndAsync();
    Console.WriteLine($"listing: {string.Join(" ", NamesInListing(listing))}");

    // Every reply on the control connection is a header whose key is the reply line.
    return response.Headers
        .Select(header => header.Key)
        .ToArray();
}

// Each line of the listing ends with the file's name.
static IEnumerable<string> NamesInListing(string listing) =>
    listing
        .Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.TrimEnd('\r').Split(' ')[^1]);

// The store as the server holds it.
async Task ShowStoreAsync()
{
    SurlFolderPage page = await server.Files.ListAsync("/");
    IEnumerable<string> names = page.Entries.Select(entry => entry.Name);
    Console.WriteLine($"store: {string.Join(" ", names)}");
}
