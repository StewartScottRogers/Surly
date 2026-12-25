// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Downloads files from an in-process server into a folder tree the program builds.
// Run: dotnet run download.cs [-- folder [--no-create] [path ...]]
//   folder        where the files land (default: downloads)
//   --no-create   skip creating the folders first
//   path ...      what to fetch (default: docs/guide.txt reports/2026/summary.txt)
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;
using Surl.Api;

string folder = args.Length > 0 ? args[0] : "downloads";
bool shouldCreateFolders = !args.Contains("--no-create");
string[] paths = args
    .Skip(1)
    .Where(argument => argument != "--no-create")
    .ToArray();
if (paths.Length == 0)
{
    paths = ["docs/guide.txt", "reports/2026/summary.txt"];
}

// The server: two files in memory, on a free port.
var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
options.Files["docs/guide.txt"] = "the guide\n"u8.ToArray();
options.Files["reports/2026/summary.txt"] = "the summary\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);

int exitCode = 0;
await using CurlClient client = CurlClient.Create();
foreach (string path in paths)
{
    int pathExitCode = await DownloadAsync(path);
    if (pathExitCode != 0)
    {
        exitCode = pathExitCode;
    }
}

return exitCode;

// One download: 0 when saved, 22 when the server did not answer 200, 23 when there was no folder to save into.
async Task<int> DownloadAsync(string path)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{path}");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;

    // The URL's path, under the chosen folder.
    string target = Path.Combine(folder, path);

    // Only a 200 is a download; anything else leaves no file behind.
    if (response.StatusCode != 200)
    {
        bool doesTargetExist = File.Exists(target);
        Console.WriteLine($"{path}: {response.StatusCode} {response.ReasonPhrase}, not saved; {folder}/{path} exists: {doesTargetExist}");
        return 22;
    }

    // The folders are made first, as curl --create-dirs makes them.
    if (shouldCreateFolders)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
    }

    try
    {
        await using FileStream file = File.Create(target);
        await body.CopyToAsync(file);
        Console.WriteLine($"{path}: saved {file.Length} bytes to {folder}/{path}");
        return 0;
    }
    catch (DirectoryNotFoundException)
    {
        Console.WriteLine($"{path}: no folder for {folder}/{path}");
        return 23;
    }
}
