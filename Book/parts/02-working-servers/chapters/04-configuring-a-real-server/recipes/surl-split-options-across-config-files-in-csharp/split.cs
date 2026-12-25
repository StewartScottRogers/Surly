// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# file-based app: `dotnet run split.cs -- SCENARIO`. base.conf and test.conf are fixtures in recipe.yml,
// the same files the console recipe starts surl with.
//   both (the default), second-account, login-needed, later-file-wins, under-the-limit, ftp-limit, ftp-same-directory,
//   order-matters, command-line-after-wins, property-before-loses, command-line-directory, no-allow-after-the-files, typo
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "both";

SurlServer? startedServer = await StartServerOrReportAsync(BuildServerOptions(scenario));
if (startedServer is null)
{
    return 0;
}

await using SurlServer server = startedServer;

await using CurlClient client = CurlClient.Create();
string httpUrl = server.BoundUrls[0].ToString();
string ftpUrl = server.BoundUrls[1].ToString();
string uploadName = scenario + ".txt";
var tester = new CurlAuthenticationOptions { UserName = "tester", Password = "secret" };
var second = new CurlAuthenticationOptions { UserName = "second", Password = "pw" };
byte[] twentyOneBytes = Encoding.ASCII.GetBytes("0123456789abcdefghij\n");
byte[] eightBytes = Encoding.ASCII.GetBytes("1234567\n");

switch (scenario)
{
    case "both":
        Console.WriteLine($"tester: {await GetHelloAsync(tester)}");
        break;
    case "second-account":
        Console.WriteLine($"second: {await GetHelloAsync(second)}");
        break;
    case "login-needed":
        Console.WriteLine($"no login: {await GetHelloAsync(null)}");
        break;
    case "later-file-wins" or "order-matters":
        Console.WriteLine($"21 bytes: {await PutOverHttpAsync(twentyOneBytes)}");
        break;
    case "under-the-limit" or "command-line-after-wins" or "property-before-loses" or "no-allow-after-the-files":
        Console.WriteLine($"8 bytes: {await PutOverHttpAsync(eightBytes)}");
        break;
    case "command-line-directory":
        Console.WriteLine($"hello.txt: {await GetHelloAsync(tester)}");
        break;
    case "ftp-limit":
        Console.WriteLine($"ftp: {await PutOverFtpAsync(twentyOneBytes)}");
        break;
    case "ftp-same-directory":
        Console.WriteLine($"ftp: {await PutOverFtpAsync(eightBytes)}");
        break;
}

return 0;

// Surl.Api reads ConfigFiles in order as -K, then AdditionalArguments as the rest of the command line: so
// the last word on an option wins. The listen URLs are in code, on port 0; the options are in the files.
static SurlServerOptions BuildServerOptions(string scenario)
{
    string[] configFiles = scenario switch
    {
        "order-matters" => ["test.conf", "base.conf"],
        "typo" => ["base.conf", "bad.conf"],
        _ => ["base.conf", "test.conf"],
    };
    string[] commandLine = scenario switch
    {
        "order-matters" or "command-line-directory" => ["--directory", "site-b"],
        "command-line-after-wins" => ["--directory", "site-c", "--max-filesize", "5"],
        "property-before-loses" => ["--directory", "site-d"],
        "no-allow-after-the-files" => ["--directory", "site-e", "--no-allow-uploads"],
        _ => [],
    };

    var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0", "ftp://127.0.0.1:0" } };
    foreach (string configFile in configFiles)
    {
        options.ConfigFiles.Add(configFile);
    }

    foreach (string word in commandLine)
    {
        options.AdditionalArguments.Add(word);
    }

    if (scenario == "property-before-loses")
    {
        options.MaxFileSize = 5;
    }

    return options;
}

// The server, or null after printing why surl refused to start it.
static async Task<SurlServer?> StartServerOrReportAsync(SurlServerOptions options)
{
    try
    {
        return await SurlServer.StartAsync(options);
    }
    catch (SurlServerStartException refused)
    {
        Console.WriteLine($"refused: {refused.ExitCode}, {refused.Lines[0]}");
        return null;
    }
}

// A GET of hello.txt: the body, or the status when it is not 200.
async Task<string> GetHelloAsync(CurlAuthenticationOptions? login)
{
    var request = new CurlRequest(HttpMethod.Get, httpUrl + "hello.txt") { Authentication = login };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string bodyText = await new StreamReader(body).ReadToEndAsync();
    if (response.StatusCode != 200)
    {
        return $"status {response.StatusCode}";
    }

    return bodyText.TrimEnd();
}

// A PUT over HTTP as tester: the status the server answered.
async Task<int> PutOverHttpAsync(byte[] bytes)
{
    var request = new CurlRequest(HttpMethod.Put, httpUrl + uploadName) { Authentication = tester, Body = bytes };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await response.Body.DisposeAsync();
    return response.StatusCode;
}

// A PUT over FTP as tester: what the served directory then holds, or the CurlException's code.
async Task<string> PutOverFtpAsync(byte[] bytes)
{
    try
    {
        var upload = new CurlRequest(HttpMethod.Put, ftpUrl + uploadName) { Authentication = tester, Body = bytes };
        CurlResponse sent = await client.SendAsync(upload, CancellationToken.None);
        await sent.Body.DisposeAsync();
    }
    catch (CurlException failure)
    {
        return $"{failure.Code} ({(int)failure.Code})";
    }

    SurlFileContents storedFile = await server.Files.ReadAsync("/" + uploadName);
    string storedText = Encoding.ASCII.GetString(storedFile.Bytes.Span).TrimEnd();
    return $"ok, the directory holds {storedText}";
}
