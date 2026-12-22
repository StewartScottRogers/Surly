// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Lists and makes SFTP folders with Surl.Api and Curl.Api, in one process: a server that lists
// and takes folders, one that lists only, and one that does neither.
// Run: dotnet run program.cs
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

await using CurlClient client = CurlClient.Create();

// 1. Listings and folders on.
await using SurlServer main = await StartServerAsync(shouldListDirectories: true, shouldAllowUploads: true);
await ListFolderAsync(client, "list", main, "/");
await ListFolderAsync(client, "mkdir /reports", main, "/", "mkdir /reports");
await ListFolderAsync(client, "list again", main, "/");
await ListFolderAsync(client, "mkdir /reports", main, "/", "mkdir /reports");
await ListFolderAsync(client, "mkdir /reports/2026", main, "/reports/", "mkdir /reports/2026");
await ListFolderAsync(client, "-mkdir /archive", main, "/", "-mkdir /archive");
await ListFolderAsync(client, "list last", main, "/");

// 2. Listings on, folders off.
await using SurlServer listingOnly = await StartServerAsync(shouldListDirectories: true, shouldAllowUploads: false);
await ListFolderAsync(client, "listing-only list", listingOnly, "/");
await ListFolderAsync(client, "listing-only mkdir", listingOnly, "/", "mkdir /reports");

// 3. Neither.
await using SurlServer closed = await StartServerAsync(shouldListDirectories: false, shouldAllowUploads: false);
await ListFolderAsync(client, "closed list", closed, "/");
return 0;

// A server on a free port with a throwaway host key, one account and one file in memory.
static async Task<SurlServer> StartServerAsync(bool shouldListDirectories, bool shouldAllowUploads)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "sftp://127.0.0.1:0" },
        ThrowawayHostKey = true,
        Accounts = { new SurlAccount("alice", "s3cret") },
        ListDirectories = shouldListDirectories,
        AllowUploads = shouldAllowUploads,
    };
    options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
    return await SurlServer.StartAsync(options);
}

// One transfer: the folder at path is listed, after the quote command if there is one. VerifyPeer off is
// curl -k, which skips the check of the throwaway host key.
static async Task ListFolderAsync(CurlClient client, string label, SurlServer server, string path, string? quoteCommand = null)
{
    CurlRequest request = BuildListingRequest(server, path, quoteCommand);
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string listing = await new StreamReader(body).ReadToEndAsync();
        Console.WriteLine($"{label}: [{ReadNames(listing)}]");
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{label}: CurlException {(int)failure.Code} {failure.Code}");
    }
}

static CurlRequest BuildListingRequest(SurlServer server, string path, string? quoteCommand)
{
    var request = new CurlRequest(HttpMethod.Get, server.BoundUrl + path.TrimStart('/'))
    {
        Authentication = new CurlAuthenticationOptions { UserName = "alice", Password = "s3cret" },
        Tls = new CurlTlsOptions { Origin = new CurlTlsPeerOptions { VerifyPeer = false } },
    };
    if (quoteCommand is null)
    {
        return request;
    }

    return request with { Ftp = new CurlFtpOptions { Quote = [quoteCommand] } };
}

// The listing is in the style of ls -l: the name is the last word of each line.
static string ReadNames(string listing)
{
    IEnumerable<string> names = listing
        .Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.TrimEnd('\r'))
        .Select(line => line.Split(' ')[^1]);
    return string.Join(" ", names);
}
