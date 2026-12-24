// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A fixture calls ResetAsync between tests. When the server serves a real folder (DataDirectory), the
// reset is refused with InvalidOperationException and the folder is left as it is; served from memory
// (Files), the same call puts the files back as they were at start.
// Run: dotnet run reset-guard.cs [-- case]
//   (no argument)  serve the data folder, upload a file, reset
//   in-memory      serve the same file from memory, upload a file, reset
//   snapshot       serve the data folder and take a snapshot
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "directory";
bool isInMemory = scenario == "in-memory";

await using SurlServer server = await SurlServer.StartAsync(CreateServerOptions(isInMemory));
await using CurlClient client = CurlClient.Create();

if (scenario == "snapshot")
{
    return await TakeSnapshotAsync();
}

await UploadDraftAsync();
int exitCode = await ResetBetweenTestsAsync();

// What the next test would find, by HTTP, and on disk for the folder.
int reportStatus = await FetchStatusAsync("report.txt");
int draftStatus = await FetchStatusAsync("draft.txt");
Console.WriteLine($"GET report.txt: {reportStatus}, GET draft.txt: {draftStatus}");
if (!isInMemory)
{
    PrintDataFolder();
}

return exitCode;

// Anonymous uploads allowed; the files either the data folder on disk or the same file in memory.
static SurlServerOptions CreateServerOptions(bool isInMemory)
{
    var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, AllowUploads = true, AllowAnonymous = true };
    if (isInMemory)
    {
        options.Files["report.txt"] = "quarterly figures\n"u8.ToArray();
        return options;
    }

    options.DataDirectory = Path.GetFullPath("data");
    return options;
}

async Task<int> TakeSnapshotAsync()
{
    try
    {
        await server.SnapshotAsync();
        Console.WriteLine("snapshot taken");
        return 0;
    }
    catch (InvalidOperationException refused)
    {
        Console.WriteLine($"SnapshotAsync refused: {refused.Message}");
        return 1;
    }
}

// A test uploads a draft.
async Task UploadDraftAsync()
{
    var put = new CurlRequest(HttpMethod.Put, $"{server.BoundUrl}draft.txt")
    {
        Body = Encoding.ASCII.GetBytes("draft\n"),
    };
    CurlResponse response = await client.SendAsync(put, CancellationToken.None);
    await response.Body.DisposeAsync();
    Console.WriteLine($"upload: {response.StatusCode}");
}

// The fixture's reset between tests; a refusal is this program's exit code 1.
async Task<int> ResetBetweenTestsAsync()
{
    try
    {
        await server.ResetAsync();
        Console.WriteLine("ResetAsync: done");
        return 0;
    }
    catch (InvalidOperationException refused)
    {
        Console.WriteLine($"ResetAsync refused: {refused.Message}");
        return 1;
    }
}

async Task<int> FetchStatusAsync(string path)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{path}");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await response.Body.DisposeAsync();
    return response.StatusCode;
}

static void PrintDataFolder()
{
    IEnumerable<string?> fileNames = Directory.GetFiles("data")
        .Select(Path.GetFileName)
        .Order();
    Console.WriteLine($"data folder: {string.Join(" ", fileNames)}");
}
