// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Serves two real folders as shares, /docs readonly and /data writable, reads and uploads with Curl.Api, and starts
// a second server on the same folders. Run: dotnet run two-shares.cs -- MODE
//   serve            read a file from each share
//   readonly         upload into the readonly share, then look for the file
//   writable         upload into the other share, then read the folder on disk
//   second-readonly  a second server on the readonly folder, read from it
//   second-writable  a second server on the writable folder
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;
using Surl.Api;

string mode = args.Length > 0 ? args[0] : "serve";

// The folders behind the shares.
string sharesFolder = Path.Combine(Path.GetTempPath(), "two-shares-" + Guid.NewGuid().ToString("N"));
string docsFolder = Path.Combine(sharesFolder, "docs");
string dataFolder = Path.Combine(sharesFolder, "data");
Directory.CreateDirectory(docsFolder);
Directory.CreateDirectory(dataFolder);
File.WriteAllText(Path.Combine(docsFolder, "guide.txt"), "Read me first.\n");
File.WriteAllText(Path.Combine(dataFolder, "a.txt"), "first\n");

var bothShares = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    AllowAnonymous = true,
    AllowUploads = true,
    Shares = { "docs=" + docsFolder + ";readonly", "data=" + dataFolder },
};
await using SurlServer? server = await StartServerOrReportAsync(bothShares);
if (server is null)
{
    return 0;
}

await using CurlClient client = CurlClient.Create();
string serverUrl = server.BoundUrl.ToString();

switch (mode)
{
    case "serve":
        Console.WriteLine($"docs: {await GetAsync(serverUrl + "docs/guide.txt")}");
        Console.WriteLine($"data: {await GetAsync(serverUrl + "data/a.txt")}");
        break;
    case "readonly":
        Console.WriteLine($"upload: {await PutAsync(serverUrl + "docs/up.txt")}");
        Console.WriteLine($"on disk: {File.Exists(Path.Combine(docsFolder, "up.txt"))}");
        break;
    case "writable":
        Console.WriteLine($"upload: {await PutAsync(serverUrl + "data/up.txt")}");
        Console.WriteLine($"on disk: {File.ReadAllText(Path.Combine(dataFolder, "up.txt")).TrimEnd()}");
        break;
    case "second-readonly":
        await StartSecondServerOnReadonlyFolderAsync();
        break;
    case "second-writable":
        await StartSecondServerOnWritableFolderAsync();
        break;
    default:
        throw new ArgumentException($"unknown mode {mode}");
}

return 0;

// The server, or null after printing why surl refused to start it.
static async Task<SurlServer?> StartServerOrReportAsync(SurlServerOptions options)
{
    try
    {
        return await SurlServer.StartAsync(options);
    }
    catch (SurlServerStartException refused)
    {
        // The first line surl would have written after "surl: ".
        Console.WriteLine($"second refused: {refused.Lines[0]}");
        return null;
    }
}

// The same readonly folder, on a second server in the same process.
async Task StartSecondServerOnReadonlyFolderAsync()
{
    var readonlyDocs = new SurlServerOptions
    {
        ListenUrls = { "http://127.0.0.1:0" },
        Shares = { "docs=" + docsFolder + ";readonly" },
    };
    await using SurlServer? secondServer = await StartServerOrReportAsync(readonlyDocs);
    if (secondServer is null)
    {
        return;
    }

    Console.WriteLine($"second docs: {await GetAsync(secondServer.BoundUrl + "docs/guide.txt")}");
}

async Task StartSecondServerOnWritableFolderAsync()
{
    var writableData = new SurlServerOptions
    {
        ListenUrls = { "http://127.0.0.1:0" },
        Shares = { "data=" + dataFolder },
    };
    await using SurlServer? secondServer = await StartServerOrReportAsync(writableData);
    if (secondServer is null)
    {
        return;
    }

    Console.WriteLine("second: started");
}

// A GET: the body for a 200, the status for anything else.
async Task<string> GetAsync(string url)
{
    CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, url), CancellationToken.None);
    await using Stream body = response.Body;
    string bodyText = await new StreamReader(body).ReadToEndAsync();

    int statusCode = response.StatusCode;
    if (statusCode != 200)
    {
        return statusCode.ToString();
    }

    return bodyText.TrimEnd();
}

// A PUT of a small file: the status code.
async Task<string> PutAsync(string url)
{
    var upload = new CurlRequest(HttpMethod.Put, url) { Body = "uploaded\n"u8.ToArray() };
    CurlResponse response = await client.SendAsync(upload, CancellationToken.None);
    await using Stream body = response.Body;
    return response.StatusCode.ToString();
}
