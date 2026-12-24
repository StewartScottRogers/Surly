// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Resumes an interrupted FTP upload against an in-process server: asks for the size of the file the server
// holds, sends the rest of the local file as an append, and compares what the server then holds.
// Run: dotnet run resume-upload.cs -- MODE
//   resume       a server holding the first 65,536 bytes of 200,000, resumed
//   commands     the SIZE, APPE and STOR the server received for that resume
//   fresh        a server holding nothing
//   complete     a server holding the whole file
//   restart      the whole file sent again with no append, over the partial one
//   offset       an offset of 100000 given, so no size is asked for
//   zeros        a partial file of zeros the right length
//   longer       a server file longer than the local one
//   uploads-off  a server that accepts no uploads
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Codes;
using Curl.Api.Errors;
using Curl.Api.Options.Protocols;
using Surl.Api;

string mode = args.Length > 0 ? args[0] : "resume";

// The local file: 200,000 bytes, the same on every run.
byte[] localFile = new byte[200_000];
new Random(2026).NextBytes(localFile);

var options = new SurlServerOptions
{
    ListenUrls = { "ftp://127.0.0.1:0" },
    AllowAnonymous = true,
    AllowUploads = mode != "uploads-off",
    RecordExchanges = true,
};
await using SurlServer server = await SurlServer.StartAsync(options);

byte[] partialFile = PartialFileFor(mode, localFile);
if (partialFile.Length > 0)
{
    await server.Files.PutAsync("/update.iso", partialFile);
}

try
{
    long bytesSent = await ResumeUploadAsync("update.iso");
    byte[] heldFile = await ReadHeldFileAsync();
    string report = await DescribeResultAsync(bytesSent, heldFile);
    Console.WriteLine(report);
}
catch (CurlException failure)
{
    byte[] heldFile = await ReadHeldFileAsync();
    Console.WriteLine($"{mode}: CurlException {(int)failure.Code} {failure.Code}, server holds {heldFile.Length}");
}

return 0;

// What the interrupted upload left on the server, the first 65,536 bytes unless the mode says otherwise.
static byte[] PartialFileFor(string mode, byte[] localFile) => mode switch
{
    "fresh" => [],
    "complete" => localFile,
    "zeros" => new byte[65_536],
    "longer" => new byte[300_000],
    _ => localFile[..65_536],
};

async Task<byte[]> ReadHeldFileAsync()
{
    SurlFileContents heldFile = await server.Files.ReadAsync("/update.iso");
    return heldFile.Bytes.ToArray();
}

async Task<string> DescribeResultAsync(long bytesSent, byte[] heldFile)
{
    bool isSameAsLocal = heldFile.AsSpan().SequenceEqual(localFile);
    switch (mode)
    {
        case "commands" or "offset":
            string[] commands = await WaitForSizeAndStoreCommandsAsync();
            return $"{mode}: sent {bytesSent}; {string.Join(", ", commands)}";
        case "longer":
            return $"longer: sent {bytesSent}, server holds {heldFile.Length}";
        case "complete":
            return $"complete: sent {bytesSent}";
        default:
            return $"{mode}: sent {bytesSent}, same as local: {isSameAsLocal}";
    }
}

// Where the upload picks up: an offset given outright, as curl -C 100000 does; the start, for a restart;
// otherwise the size the server reports, as curl -C - asks for it.
async Task<long> ChooseOffsetAsync(string fileName) => mode switch
{
    "offset" => 100_000,
    "restart" => 0,
    _ => await RemoteSizeAsync(fileName),
};

// The size of a remote file, as curl -C - asks for it: a HEAD request, which sends SIZE and no more, whose answer
// arrives as Content-Length. A file that is not there is 0.
async Task<long> RemoteSizeAsync(string fileName)
{
    await using CurlClient client = CurlClient.Create();
    try
    {
        var request = new CurlRequest(HttpMethod.Head, $"{server.BoundUrl}{fileName}");
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        await body.CopyToAsync(Stream.Null);
        string contentLength = response.Headers.Single(header => header.Key == "Content-Length").Value;
        return long.Parse(contentLength);
    }
    catch (CurlException missing) when (missing.Code == CurlCode.RemoteFileNotFound)
    {
        return 0;
    }
}

// The rest of the local file after the offset, sent as an append, or all of it as an ordinary upload when
// the offset is 0. Returns how many bytes went. Nothing is sent when nothing is left.
async Task<long> ResumeUploadAsync(string fileName)
{
    long offset = await ChooseOffsetAsync(fileName);
    bool isNothingLeft = offset >= localFile.Length;
    if (isNothingLeft)
    {
        return 0;
    }

    byte[] remainingBytes = localFile[(int)offset..];
    var request = new CurlRequest(HttpMethod.Put, $"{server.BoundUrl}{fileName}")
    {
        Body = remainingBytes,
        // Append is curl -T --append: APPE, where a plain upload is STOR.
        Ftp = new CurlFtpOptions { Append = offset > 0 },
    };
    await using CurlClient client = CurlClient.Create();
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    await body.CopyToAsync(Stream.Null);
    return remainingBytes.Length;
}

// The record can trail the client by a moment, so look again until it holds the upload's APPE or STOR, for up to 10 s.
async Task<string[]> WaitForSizeAndStoreCommandsAsync()
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    string[] commands = RecordedSizeAndStoreCommands();
    while (!commands.Any(IsUploadCommand) && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
        commands = RecordedSizeAndStoreCommands();
    }

    return commands;
}

// The commands that ask for a size or store bytes, in order, with the names they carried.
string[] RecordedSizeAndStoreCommands() =>
    server.Exchanges
        .SelectMany(exchange => Encoding.ASCII.GetString(exchange.Received).Split("\r\n"))
        .Where(line => line.StartsWith("SIZE ") || line.StartsWith("REST ") || IsUploadCommand(line))
        .ToArray();

static bool IsUploadCommand(string line) =>
    line.StartsWith("APPE ") || line.StartsWith("STOR ");
