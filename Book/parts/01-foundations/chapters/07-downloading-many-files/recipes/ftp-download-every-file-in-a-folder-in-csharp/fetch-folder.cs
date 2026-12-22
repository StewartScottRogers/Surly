// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Downloads every file of an FTP folder with Curl.Api: list it, skip the subfolders, fetch the rest, and
// compare each local copy with what Surl.Api serves.
// Run: dotnet run fetch-folder.cs [-- refused|folder|vanished|sub]
//   (no argument) the folder /pub/, three files, a subfolder and a dot file
//   refused       the same server without ListDirectories
//   folder        a subfolder asked for as if it were a file
//   vanished      a name that is listed no more
//   hidden        the dot file, asked for by name
//   sub           the subfolder, fetched by the same routine
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "pub";

// The server: anonymous FTP that lists folders, holding a folder of three files, a subfolder and a dot file.
var options = new SurlServerOptions
{
    ListenUrls = { "ftp://127.0.0.1:0" },
    AllowAnonymous = true,
    ListDirectories = scenario != "refused",
};
options.Files["pub/a.txt"] = "alpha\n"u8.ToArray();
options.Files["pub/b.txt"] = "bravo\n"u8.ToArray();
options.Files["pub/c.txt"] = "charlie\n"u8.ToArray();
options.Files["pub/.hidden"] = "not served\n"u8.ToArray();
options.Files["pub/archive/old.txt"] = "from last year\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
await using CurlClient client = CurlClient.Create();

switch (scenario)
{
    case "pub":
        return await DownloadFolderAsync("pub");
    case "sub":
        return await DownloadFolderAsync("pub/archive");
    case "refused":
        await ReportRefusalAsync("listing", () => ListFolderAsync("pub"));
        return 0;
    case "folder":
        await ReportRefusalAsync("archive as a file", () => FetchAsync("pub/archive"));
        return 0;
    default:
        string name = scenario == "hidden" ? ".hidden" : "gone.txt";
        await ReportRefusalAsync(name, () => FetchAsync($"pub/{name}"));
        return 0;
}

// Curl.Api throws a CurlException for a refusal; the program prints its code as a number and a name.
static async Task ReportRefusalAsync(string label, Func<Task> attempt)
{
    try
    {
        await attempt();
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{label}: {(int)failure.Code} {failure.Code}");
    }
}

// The long listing of a folder: GET on its URL, ending in a slash. Curl.Api has no names-only switch,
// so each line is read as the first character for the type and the last word for the name.
async Task<List<(bool IsFolder, string Name)>> ListFolderAsync(string folder)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{folder}/");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string listing = await new StreamReader(body).ReadToEndAsync();
    return listing
        .Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.TrimEnd('\r'))
        .Select(line => (IsFolder: line[0] == 'd', Name: line[(line.LastIndexOf(' ') + 1)..]))
        .ToList();
}

async Task<byte[]> FetchAsync(string path)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{path}");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    using var copy = new MemoryStream();
    await body.CopyToAsync(copy);
    return copy.ToArray();
}

// List the folder, skip the subfolders, fetch each file into out/, and compare it with the server's bytes.
async Task<int> DownloadFolderAsync(string folder)
{
    List<(bool IsFolder, string Name)> entries = await ListFolderAsync(folder);
    IEnumerable<string> shownNames = entries.Select(entry => entry.IsFolder ? $"{entry.Name}/" : entry.Name);
    Console.WriteLine($"listing: {string.Join(" ", shownNames)}");

    string localFolder = Path.Combine("out", folder);
    Directory.CreateDirectory(localFolder);

    bool areAllIdentical = true;
    foreach ((bool isFolder, string name) in entries)
    {
        if (isFolder)
        {
            Console.WriteLine($"skip {name}/");
            continue;
        }

        areAllIdentical &= await DownloadAndCompareAsync(folder, name, localFolder);
    }

    IEnumerable<string?> savedNames = Directory.GetFiles(localFolder)
        .Select(Path.GetFileName)
        .Order();
    Console.WriteLine($"in out/{folder}: {string.Join(" ", savedNames)}");
    return areAllIdentical ? 0 : 1;
}

async Task<bool> DownloadAndCompareAsync(string folder, string name, string localFolder)
{
    byte[] downloaded = await FetchAsync($"{folder}/{name}");
    File.WriteAllBytes(Path.Combine(localFolder, name), downloaded);

    SurlFileContents served = await server.Files.ReadAsync($"/{folder}/{name}");
    bool isIdentical = downloaded.AsSpan().SequenceEqual(served.Bytes.Span);

    string verdict = isIdentical ? "identical to the server's" : "DIFFERENT from the server's";
    Console.WriteLine($"get {name}: {downloaded.Length} bytes, {verdict}");
    return isIdentical;
}
