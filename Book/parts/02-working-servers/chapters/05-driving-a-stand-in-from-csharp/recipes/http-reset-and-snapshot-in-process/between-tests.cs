// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Puts one in-process Surl.Api server back between tests: a snapshot after seeding, a restore
// after each test, a reset after the last.
// Run: dotnet run between-tests.cs [-- other-server|on-disk]
//   (no argument)  seed, snapshot, let a client change things, restore, reset
//   other-server   restore the snapshot into a second server
//   on-disk        reset and snapshot a server whose files are on disk
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;
using Curl.Api.Options.Authentication;
using Surl.Api;

string mode = args.Length > 0 ? args[0] : "tests";

if (mode == "on-disk")
{
    return await ShowOnDiskRefusalsAsync();
}

// The server: uploads on, one account to upload as, one file given at start.
var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, AllowUploads = true };
options.Accounts.Add(new SurlAccount("alice", "secret"));
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);

// The class fixture: seed what every test needs, then snapshot it.
await server.Files.PutAsync("/user.json", "{\"name\":\"alice\"}\n"u8.ToArray());
SurlSnapshot clean = await server.SnapshotAsync();
await PrintServedFilesAsync("seeded");

if (mode == "other-server")
{
    bool isRefused = await IsRestoreIntoAnotherServerRefusedAsync(clean);
    if (isRefused)
    {
        Console.WriteLine("another server's snapshot: ArgumentException");
        return 1;
    }
}

// One test: its client uploads a new file and overwrites the seeded one.
await using (CurlClient client = CurlClient.Create())
{
    int reportStatus = await UploadAsync(client, "report.csv", "a,b\n"u8.ToArray());
    Console.WriteLine($"PUT /report.csv: {reportStatus}");
    int userStatus = await UploadAsync(client, "user.json", "{}\n"u8.ToArray());
    Console.WriteLine($"PUT /user.json: {userStatus}");
}

await PrintServedFilesAsync("after the test");

// Before the next test: back to the snapshot.
await server.RestoreAsync(clean);
await PrintServedFilesAsync("restored");

// After the last test: back to how the server started.
await server.ResetAsync();
await PrintServedFilesAsync("reset");
return 0;

// The served root as the test sees it, read without a client: each file and its size.
async Task PrintServedFilesAsync(string when)
{
    SurlFolderPage page = await server.Files.ListAsync("/");
    IEnumerable<string> filesWithSizes = page.Entries.Select(entry => $"{entry.Name} {entry.ByteCount}");
    Console.WriteLine($"{when}: {string.Join(", ", filesWithSizes)}");
}

// An upload as the code under test would make it: PUT, logged in with Digest.
async Task<int> UploadAsync(CurlClient client, string path, byte[] contents)
{
    var put = new CurlRequest(HttpMethod.Put, $"{server.BoundUrl}{path}")
    {
        Body = contents,
        Authentication = new CurlAuthenticationOptions
        {
            UserName = "alice",
            Password = "secret",
            HttpAuthentication = HttpAuthenticationMethods.Digest,
        },
    };
    CurlResponse response = await client.SendAsync(put, CancellationToken.None);
    await using Stream body = response.Body;
    await body.CopyToAsync(Stream.Null);
    return response.StatusCode;
}

// A snapshot belongs to the server that took it.
static async Task<bool> IsRestoreIntoAnotherServerRefusedAsync(SurlSnapshot snapshot)
{
    var otherOptions = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
    await using SurlServer otherServer = await SurlServer.StartAsync(otherOptions);
    try
    {
        await otherServer.RestoreAsync(snapshot);
        return false;
    }
    catch (ArgumentException)
    {
        return true;
    }
}

// A server whose files are in a real directory refuses to reset or snapshot them.
static async Task<int> ShowOnDiskRefusalsAsync()
{
    DirectoryInfo dataDirectory = Directory.CreateTempSubdirectory();
    var onDiskOptions = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, DataDirectory = dataDirectory.FullName };
    await using (SurlServer onDiskServer = await SurlServer.StartAsync(onDiskOptions))
    {
        await TryStoreOperationAsync("ResetAsync", () => onDiskServer.ResetAsync());
        await TryStoreOperationAsync("SnapshotAsync", () => onDiskServer.SnapshotAsync());
    }

    dataDirectory.Delete(recursive: true);
    return 0;
}

static async Task TryStoreOperationAsync(string operationName, Func<Task> operation)
{
    try
    {
        await operation();
        Console.WriteLine($"{operationName}: done");
    }
    catch (InvalidOperationException)
    {
        Console.WriteLine($"{operationName}: InvalidOperationException");
    }
}
