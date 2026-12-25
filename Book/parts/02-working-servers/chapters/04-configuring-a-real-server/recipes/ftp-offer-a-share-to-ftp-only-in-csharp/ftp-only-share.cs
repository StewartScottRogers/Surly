// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Serves two folders as shares on one in-process server, one limited to FTP, and reads each over FTP,
// FTPS and HTTP with Curl.Api.
// Run: dotnet run ftp-only-share.cs -- MODE
//   ftp, http, ftps  the FTP-only share, drop/report.txt, over each listener
//   open-ftp, open-http  the share with no limit, public/readme.txt, over each
//   root             the names the FTP listing of the root holds
//   http-folder      the FTP-only share's folder over HTTP
//   unknown-scheme   a protocols= value that names no scheme
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;
using Curl.Api.Options.Network;
using Surl.Api;

string mode = args.Length > 0 ? args[0] : "ftp";

// The folders behind the shares.
string sharesFolder = Path.Combine(Path.GetTempPath(), "ftp-only-share-" + Guid.NewGuid().ToString("N"));
string dropFolder = Path.Combine(sharesFolder, "drop");
string publicFolder = Path.Combine(sharesFolder, "public");
Directory.CreateDirectory(dropFolder);
Directory.CreateDirectory(publicFolder);
File.WriteAllText(Path.Combine(dropFolder, "report.txt"), "totals\n");
File.WriteAllText(Path.Combine(publicFolder, "readme.txt"), "open to all\n");

string dropProtocols = mode == "unknown-scheme" ? "nope" : "ftp";
var options = new SurlServerOptions
{
    ListenUrls = { "ftp://127.0.0.1:0", "http://127.0.0.1:0", "ftps://127.0.0.1:0" },
    AllowAnonymous = true,
    ListDirectories = true,
    SelfSigned = true,
    Shares =
    {
        "drop=" + dropFolder + ";protocols=" + dropProtocols,
        "public=" + publicFolder,
    },
};

await using SurlServer? server = await StartServerOrReportAsync(options);
if (server is null)
{
    return 0;
}

string ftpUrl = server.BoundUrls[0].ToString();
string httpUrl = server.BoundUrls[1].ToString();
string ftpsUrl = server.BoundUrls[2].ToString();

string result = mode switch
{
    "ftp" => await FetchAsync(ftpUrl + "drop/report.txt"),
    "http" => await FetchAsync(httpUrl + "drop/report.txt"),
    "ftps" => await FetchAsync(ftpsUrl + "drop/report.txt"),
    "open-ftp" => await FetchAsync(ftpUrl + "public/readme.txt"),
    "open-http" => await FetchAsync(httpUrl + "public/readme.txt"),
    "http-folder" => await FetchAsync(httpUrl + "drop/"),
    "root" => await ListRootNamesAsync(ftpUrl),
    _ => throw new ArgumentException($"unknown mode {mode}"),
};
Console.WriteLine($"{mode}: {result}");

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
        Console.WriteLine($"refused: {refused.Lines[0]}");
        return null;
    }
}

// The long listing of the root: the last word of each line is a name.
static async Task<string> ListRootNamesAsync(string ftpUrl)
{
    string listing = await FetchAsync(ftpUrl);
    IEnumerable<string> names = listing
        .Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.TrimEnd().Split(' ').Last())
        .Order();
    return string.Join(" ", names);
}

// One GET with a client of its own: the body for a 200, the status for anything else over plain HTTP.
// A self-signed certificate is accepted here, which is for a test on your own machine only.
static async Task<string> FetchAsync(string url)
{
    await using CurlClient client = CurlClient.Create(new CurlClientOptions
    {
        Tls = new CurlTlsOptions { Origin = new CurlTlsPeerOptions { VerifyPeer = false } },
    });
    CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, url), CancellationToken.None);
    await using Stream body = response.Body;
    string bodyText = await new StreamReader(body).ReadToEndAsync();

    int statusCode = response.StatusCode;
    bool isPlainHttp = url.StartsWith("http") && !url.StartsWith("https");
    if (isPlainHttp && statusCode != 200)
    {
        return statusCode.ToString();
    }

    return bodyText.TrimEnd();
}
