// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of a resuming download over FTP: the server drops the connection at the first RETR, and the
// client asks again from the end of what it already has, until the file is whole.
// Run: dotnet run program.cs [-- <case>]
//   (none)    a partial copy of 65,536 bytes is resumed (the default)
//   longer    the local copy is longer than the server's file
//   checked   the same resume without IgnoreContentLength
//   whole     the local copy is already the whole file
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using Curl.Api;
using Curl.Api.Codes;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Output;
using Surl.Protocol.Abstractions;

const string LocalCopy = "image.iso";
const int MostTries = 3;

string chosenCase = args.Length > 0 ? args[0] : "resume";
bool shouldIgnoreContentLength = chosenCase != "checked";

// The image: 200,000 bytes that repeat from run to run.
byte[] image = new byte[200_000];
new Random(7).NextBytes(image);

// The server: anonymous FTP, the image in memory, and one rule that drops the connection, unanswered,
// at the first RETR of the image. Its log is kept to count the restarts it answered.
var serverLog = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "ftp://127.0.0.1:0" },
    AllowAnonymous = true,
    Log = serverLog,
    LogLevel = LogLevel.Verbose,
    Faults = { SurlFault.DropConnection() with { Stage = FaultStage.Command, Command = "RETR", Path = "/image.iso", Times = 1 } },
};
options.Files["image.iso"] = image;
await using SurlServer server = await SurlServer.StartAsync(options);

// What a download cut off at 65,536 bytes leaves on disk; for "longer", another file of 300,000 bytes;
// for "whole", the whole image.
File.WriteAllBytes(LocalCopy, ChooseStartingCopy(chosenCase, image));

await using CurlClient client = CurlClient.Create();
for (int attempt = 1; attempt <= MostTries; attempt++)
{
    bool isWorthAnotherTry = await TryToResumeAsync(attempt);
    if (!isWorthAnotherTry)
    {
        break;
    }
}

// The test's check: the local file against the server's, and the restarts the server answered.
byte[] copy = File.ReadAllBytes(LocalCopy);
bool isIdenticalToTheServers = copy.AsSpan().SequenceEqual(image);
string comparison = isIdenticalToTheServers ? "identical to the server's" : "DIFFERENT from the server's";
Console.WriteLine($"{LocalCopy}: {copy.Length} bytes, {comparison}");

string[] logLines = serverLog.ToString().Split('\n');
Console.WriteLine($"server answered: {logLines.Count(line => line.Contains("> 350 Restarting at"))} restarts");
Console.WriteLine($"server dropped: {logLines.Count(line => line.Contains("RETR dropped the connection, unanswered, by fault rule f1"))}");
return isIdenticalToTheServers ? 0 : 1;

static byte[] ChooseStartingCopy(string caseName, byte[] image)
{
    return caseName switch
    {
        "longer" => new byte[300_000],
        "whole" => image,
        _ => image[..65_536],
    };
}

// Answers whether the attempt ended in a dropped connection that another try could get past.
async Task<bool> TryToResumeAsync(int attempt)
{
    long bytesAlreadyOnDisk = new FileInfo(LocalCopy).Length;
    try
    {
        await DownloadTheRestAsync(bytesAlreadyOnDisk);
        long bytesFetched = new FileInfo(LocalCopy).Length - bytesAlreadyOnDisk;
        Console.WriteLine($"try {attempt}: from {bytesAlreadyOnDisk}: {bytesFetched} bytes");
        return false;
    }
    catch (CurlException failure)
    {
        // A dropped connection is worth another try from the new end of the file; anything else is not.
        Console.WriteLine($"try {attempt}: from {bytesAlreadyOnDisk}: {failure.Code}, copy still {new FileInfo(LocalCopy).Length} bytes");
        return failure.Code == CurlCode.RecvError;
    }
}

async Task DownloadTheRestAsync(long bytesAlreadyOnDisk)
{
    // REST asks the server to start after the bytes we have; it is sent after TYPE, just before RETR.
    // IgnoreContentLength stops the client checking the bytes against SIZE, which is the whole file's.
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}image.iso")
    {
        Ftp = new CurlFtpOptions { PreQuote = [$"REST {bytesAlreadyOnDisk}"] },
        Http = new CurlHttpOptions { IgnoreContentLength = shouldIgnoreContentLength },
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    await using FileStream file = new(LocalCopy, FileMode.Append);
    await body.CopyToAsync(file);
}
