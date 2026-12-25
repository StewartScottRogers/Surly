// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Builds a nested folder of files in a running in-process server with Files.PutAsync, then looks
// at it as HTTP and FTP clients and as the store itself.
// Run: dotnet run program.cs [-- list|ftp-listing|ftp-file|http-folder|overwrite|relative|no-login|listings-off]
//   (no argument)  seed the tree, fetch every file over HTTP
//   list           walk the tree with Files.ListAsync
//   ftp-listing    list the root and a folder over FTP
//   ftp-file       fetch a nested file over FTP
//   http-folder    ask HTTP for a folder
//   overwrite      put one path twice and fetch it
//   relative       put a path with no leading slash
//   no-login       a server that accepts no anonymous login
//   listings-off   a server that answers no FTP listings
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "solution";

// One server, two schemes: HTTP and FTP see the same store. Port 0 takes a free port for each.
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0", "ftp://127.0.0.1:0" },
    AllowAnonymous = scenario != "no-login",
    ListDirectories = scenario != "listings-off",
};
await using SurlServer server = await SurlServer.StartAsync(options);
string httpUrl = server.BoundUrls[0].ToString();
string ftpUrl = server.BoundUrls[1].ToString();
await using CurlClient client = CurlClient.Create();

// The tree, built after the server is up. Paths start with a slash; folders come with their files.
var tree = new Dictionary<string, string>
{
    ["/readme.txt"] = "top level\n",
    ["/reports/index.txt"] = "reports\n",
    ["/reports/2026/q1.csv"] = "region,total\nnorth,10\n",
    ["/reports/2026/q2.csv"] = "region,total\nnorth,12\n",
    ["/reports/2027/plan.txt"] = "next year\n",
};
if (scenario != "relative")
{
    await SeedTreeAsync();
}

try
{
    await RunScenarioAsync(scenario);
}
catch (CurlException failure)
{
    // The numbers curl exits with: 67 for a refused login, 19 for a listing it cannot get.
    Console.WriteLine($"CurlException {(int)failure.Code} {failure.Code}");
}
catch (ArgumentException failure)
{
    string firstLine = failure.Message.Split('\n')[0];
    Console.WriteLine($"ArgumentException: {firstLine}");
}

return 0;

async Task SeedTreeAsync()
{
    foreach ((string path, string text) in tree)
    {
        await server.Files.PutAsync(path, Encoding.UTF8.GetBytes(text));
    }
}

async Task RunScenarioAsync(string scenario)
{
    switch (scenario)
    {
        case "solution":
            await FetchEveryFileOverHttpAsync();
            break;
        case "list":
            await PrintTreeAsync("/", "");
            break;
        case "ftp-listing":
            await PrintFtpListingsAsync();
            break;
        case "ftp-file":
            FetchResult nestedFile = await FetchAsync(ftpUrl + "reports/2026/q1.csv");
            Console.Write(nestedFile.Body);
            break;
        case "http-folder":
            FetchResult reportsFolder = await FetchAsync(httpUrl + "reports/");
            Console.WriteLine($"/reports/: {reportsFolder.StatusCode}");
            FetchResult yearFolder = await FetchAsync(httpUrl + "reports/2026/");
            Console.WriteLine($"/reports/2026/: {yearFolder.StatusCode}");
            break;
        case "overwrite":
            await server.Files.PutAsync("/reports/index.txt", "revised\n"u8.ToArray());
            FetchResult revisedFile = await FetchAsync(httpUrl + "reports/index.txt");
            Console.Write(revisedFile.Body);
            break;
        case "relative":
            await server.Files.PutAsync("reports/index.txt", "x\n"u8.ToArray());
            break;
        case "no-login":
            FetchResult overHttp = await FetchAsync(httpUrl + "readme.txt");
            Console.WriteLine($"HTTP: {overHttp.StatusCode}");
            await FetchAsync(ftpUrl + "readme.txt");
            break;
        case "listings-off":
            await PrintTreeAsync("/reports", "");
            await FetchAsync(ftpUrl + "reports/");
            break;
    }
}

async Task FetchEveryFileOverHttpAsync()
{
    foreach (string path in tree.Keys.Order())
    {
        string relativePath = path[1..];
        FetchResult fetched = await FetchAsync(httpUrl + relativePath);
        Console.WriteLine($"{path}: {fetched.StatusCode} {fetched.Body.Length} bytes");
    }
}

async Task PrintFtpListingsAsync()
{
    foreach (string folder in new[] { "", "reports/", "reports/2026/" })
    {
        FetchResult listing = await FetchAsync(ftpUrl + folder);
        IEnumerable<string> names = listing.Body
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(NameFromLongListingLine);
        Console.WriteLine($"/{folder}: {string.Join(" ", names)}");
    }
}

// The long listing: the first character is the type, the last word the name. A folder gets a slash.
static string NameFromLongListingLine(string line)
{
    string name = line.Trim().Split(' ').Last();
    bool isFolder = line[0] == 'd';
    return isFolder ? name + "/" : name;
}

async Task<FetchResult> FetchAsync(string url)
{
    var request = new CurlRequest(HttpMethod.Get, url);
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string text = await new StreamReader(body).ReadToEndAsync();
    return new FetchResult(response.StatusCode, text);
}

// Files.ListAsync lists one level of the store, in name order, whatever the listing options say.
async Task PrintTreeAsync(string folder, string indent)
{
    SurlFolderPage page = await server.Files.ListAsync(folder);
    foreach (SurlFolderEntry entry in page.Entries)
    {
        if (!entry.IsFolder)
        {
            Console.WriteLine($"{indent}{entry.Name} ({entry.ByteCount} bytes)");
            continue;
        }

        Console.WriteLine($"{indent}{entry.Name}/");
        string subfolder = $"{folder.TrimEnd('/')}/{entry.Name}";
        await PrintTreeAsync(subfolder, indent + "  ");
    }
}

record FetchResult(int StatusCode, string Body);
