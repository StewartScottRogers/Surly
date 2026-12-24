// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A logger appends lines to a file on an in-process FTP server with Curl.Api, and the test reads the
// whole file back from the server's store.
// Run: dotnet run append-log.cs [-- replace|edges|uploads-off|too-big|no-login]
//   (no argument) two appends, the file after each, and the commands the server received
//   replace       the same upload without Append, which replaces the file
//   edges         an append to a file that is not there, and to one with no final newline
//   uploads-off   a server that accepts no uploads
//   too-big       a server whose size limit the appended file would pass
//   no-login      a server that accepts no anonymous login
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "append";

var options = new SurlServerOptions
{
    ListenUrls = { "ftp://127.0.0.1:0" },
    AllowAnonymous = scenario != "no-login",
    AllowUploads = scenario != "uploads-off",
    MaxFileSize = scenario == "too-big" ? 15 : null,
    RecordExchanges = true,
};
options.Files["log.txt"] = "first line\n"u8.ToArray();
options.Files["replace.txt"] = "old contents\n"u8.ToArray();
options.Files["no-newline.txt"] = "no newline"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);

// One client for the whole run, so every request is on one control connection and one exchange.
await using CurlClient client = CurlClient.Create();

try
{
    switch (scenario)
    {
        case "append":
            await AppendTwoLinesAsync();
            break;
        case "replace":
            await ReplaceAFileAsync();
            break;
        case "edges":
            await AppendAtTheEdgesAsync();
            break;
        default:
            await UploadLineAsync("log.txt", "second line\n", shouldAppend: true);
            break;
    }
}
catch (CurlException failure)
{
    Console.WriteLine($"{scenario}: CurlException {(int)failure.Code} {failure.Code}");
    await ShowStoredFileAsync("log.txt");
}

return 0;

async Task AppendTwoLinesAsync()
{
    await UploadLineAsync("log.txt", "second line\n", shouldAppend: true);
    await ShowStoredFileAsync("log.txt");
    await UploadLineAsync("log.txt", "third line\n", shouldAppend: true);
    await ShowStoredFileAsync("log.txt");
    await ShowUploadCommandsAsync(expectedUploads: 2);
}

async Task ReplaceAFileAsync()
{
    await UploadLineAsync("replace.txt", "third line\n", shouldAppend: false);
    await ShowStoredFileAsync("replace.txt");
    await ShowUploadCommandsAsync(expectedUploads: 1);
}

async Task AppendAtTheEdgesAsync()
{
    await UploadLineAsync("fresh.txt", "second line\n", shouldAppend: true);
    await ShowStoredFileAsync("fresh.txt");
    await UploadLineAsync("no-newline.txt", "second line\n", shouldAppend: true);
    await ShowStoredFileAsync("no-newline.txt");
}

// One upload: STOR, or APPE when Append is set, which is curl --append.
async Task UploadLineAsync(string fileName, string line, bool shouldAppend)
{
    var request = new CurlRequest(HttpMethod.Put, $"{server.BoundUrl}{fileName}")
    {
        Body = Encoding.UTF8.GetBytes(line),
        Ftp = new CurlFtpOptions { Append = shouldAppend },
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    await body.CopyToAsync(Stream.Null);
}

// The file as the server holds it, with its line ends written out.
async Task ShowStoredFileAsync(string fileName)
{
    SurlFileContents file = await server.Files.ReadAsync("/" + fileName);
    string text = Encoding.UTF8.GetString(file.Bytes.Span);
    string textWithLineEndsShown = text.Replace("\n", "\\n");
    Console.WriteLine($"{fileName}: {textWithLineEndsShown}");
}

async Task ShowUploadCommandsAsync(int expectedUploads)
{
    string[] uploadCommands = await WaitForUploadCommandsAsync(expectedUploads);
    Console.WriteLine($"commands: {string.Join(", ", uploadCommands)}");
}

// The record can trail the client by a moment, so look again until it holds one command per upload, for up to 10 s.
async Task<string[]> WaitForUploadCommandsAsync(int expectedUploads)
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    string[] uploadCommands = RecordedUploadCommands();
    while (uploadCommands.Length < expectedUploads && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
        uploadCommands = RecordedUploadCommands();
    }

    return uploadCommands;
}

// The upload commands the server received, with the names they carried.
string[] RecordedUploadCommands()
{
    string received = Encoding.ASCII.GetString(server.Exchanges[0].Received);
    return received
        .Split("\r\n")
        .Where(IsUploadCommand)
        .ToArray();
}

static bool IsUploadCommand(string line) =>
    line.StartsWith("APPE ") || line.StartsWith("STOR ");
