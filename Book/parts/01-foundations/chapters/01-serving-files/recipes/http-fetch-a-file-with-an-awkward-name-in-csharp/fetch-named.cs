// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Fetches files with awkward names from an in-process server, building each URL one of three ways.
// Run: dotnet run fetch-named.cs -- <how> [name]
//   how    escape (the default): Uri.EscapeDataString on the name; raw: the name as typed;
//          uri: new Uri(baseUri, name)
//   name   one file name to ask for; with none, all three awkward names
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string howToBuildUrl = args.Length > 0 ? args[0] : "escape";
string[] fileNames = args.Length > 1 ? [args[1]] : ["my file.txt", "café.txt", "a#b.txt"];

await using SurlServer server = await SurlServer.StartAsync(CreateServerWithAwkwardNames());
await using CurlClient client = CurlClient.Create();

int unservedFileCount = 0;
foreach (string fileName in fileNames)
{
    string url = BuildUrl(server.BoundUrl, fileName, howToBuildUrl);
    bool wasServed = await FetchAndReportAsync(client, url, server.BoundUrl);
    if (!wasServed)
    {
        unservedFileCount++;
    }
}

// Exit 0 when every name was served, 1 otherwise: the program's choice, as for curl -f.
return unservedFileCount == 0 ? 0 : 1;

// The server holds the real names, and a file called a, to see where a raw # leads.
static SurlServerOptions CreateServerWithAwkwardNames()
{
    var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
    options.Files["my file.txt"] = "spaced\n"u8.ToArray();
    options.Files["café.txt"] = "accented\n"u8.ToArray();
    options.Files["a#b.txt"] = "hashed\n"u8.ToArray();
    options.Files["a"] = "just a\n"u8.ToArray();
    return options;
}

static string BuildUrl(Uri serverUrl, string fileName, string howToBuildUrl) => howToBuildUrl switch
{
    "raw" => serverUrl + fileName,
    "uri" => new Uri(serverUrl, fileName).AbsoluteUri,
    _ => serverUrl + Uri.EscapeDataString(fileName),
};

static async Task<bool> FetchAndReportAsync(CurlClient client, string url, Uri serverUrl)
{
    string requestedPath = url[serverUrl.ToString().Length..];
    try
    {
        CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, url), CancellationToken.None);
        string bodyText = await ReadBodyTextAsync(response);
        Console.WriteLine($"{requestedPath} -> {response.StatusCode} {bodyText}".TrimEnd());

        bool wasServed = response.StatusCode == 200 && bodyText.Length > 0;
        return wasServed;
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{requestedPath} -> CurlException {(int)failure.Code} {failure.Code}");
        return false;
    }
}

static async Task<string> ReadBodyTextAsync(CurlResponse response)
{
    await using Stream body = response.Body;
    var reader = new StreamReader(body);
    string bodyText = await reader.ReadToEndAsync();
    return bodyText.Trim();
}
