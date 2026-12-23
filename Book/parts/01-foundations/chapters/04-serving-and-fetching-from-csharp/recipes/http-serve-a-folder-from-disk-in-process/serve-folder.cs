// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Serves a folder on disk with Surl.Api and fetches from it with Curl.Api, in one process.
// Run: dotnet run serve-folder.cs -- <case>
//   fetch        serve site/ and fetch hello.txt (the default)
//   state        show the .surl folder the server keeps in site/, and try to fetch from it
//   new-file     write a file into site/ while the server runs, then fetch it
//   second       start a second server on the same folder
//   both         give DataDirectory and Files together
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;
using Surl.Api;

string caseName = args.Length > 0 ? args[0] : "fetch";

// The server: the folder site/ on disk, on a free port of the loopback address.
var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, DataDirectory = "site" };
if (caseName == "both")
{
    options.Files["hello.txt"] = "hello from memory\n"u8.ToArray();
    try
    {
        await SurlServer.StartAsync(options);
    }
    catch (ArgumentException misused)
    {
        Console.WriteLine($"ArgumentException: {misused.Message}");
        return 2;
    }
}

await using SurlServer server = await SurlServer.StartAsync(options);
await using CurlClient client = CurlClient.Create();

switch (caseName)
{
    case "state":
        // The server's own state, kept in the folder it serves, and never served.
        bool hasLockFile = File.Exists(Path.Combine("site", ".surl", "lock"));
        Console.WriteLine($"site/.surl/lock exists: {hasLockFile}");
        await FetchAsync(".surl/lock");
        await FetchAsync(".surl/");
        break;

    case "new-file":
        await File.WriteAllTextAsync(Path.Combine("site", "later.txt"), "written while serving\n");
        await FetchAsync("later.txt");
        break;

    case "second":
        return await TryStartSecondServerOnTheSameFolderAsync();

    default:
        await FetchAsync("hello.txt");
        break;
}

return 0;

async Task FetchAsync(string path)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{path}");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    var reader = new StreamReader(body);
    string text = await reader.ReadToEndAsync();
    Console.WriteLine($"/{path}: {response.StatusCode} {response.ReasonPhrase}");
    if (response.StatusCode == 200)
    {
        Console.Write(text);
    }
}

static async Task<int> TryStartSecondServerOnTheSameFolderAsync()
{
    var secondOptions = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, DataDirectory = "site" };
    try
    {
        await using SurlServer second = await SurlServer.StartAsync(secondOptions);
    }
    catch (SurlServerStartException refused)
    {
        Console.WriteLine($"second server refused: {(int)refused.ExitCode} ({refused.ExitCode})");
        return (int)refused.ExitCode;
    }

    return 0;
}
