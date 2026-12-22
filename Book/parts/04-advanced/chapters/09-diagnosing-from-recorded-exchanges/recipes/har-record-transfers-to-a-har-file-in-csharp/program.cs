// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test's check that fails keeps a HAR file of the request it made, through Curl.Api's extension option har.
// Run: dotnet run program.cs [-- <scenario>]
//   fails       the check expects 200 for a file that is not there, so it fails and the HAR is kept (the default)
//   passes      the check passes, and the HAR is written all the same
//   several     two requests, each with its own HAR file
//   refused     nothing listens, so the request throws, and the HAR is still written
//   bad-path    the HAR file's folder is not there
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Text;
using System.Text.Json;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "fails";

var serverOptions = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
serverOptions.Files["hello.txt"] = Encoding.ASCII.GetBytes("hello from surl\n");
await using SurlServer server = await SurlServer.StartAsync(serverOptions);

switch (scenario)
{
    case "fails":
        await RunCheck("check-missing", "missing.txt", expectedStatus: 200);
        break;
    case "passes":
        await RunCheck("check-hello", "hello.txt", expectedStatus: 200);
        break;
    case "several":
        await RunCheck("check-first", "hello.txt", expectedStatus: 200);
        await RunCheck("check-second", "missing.txt", expectedStatus: 404);
        break;
    case "refused":
        await RunRefused();
        break;
    case "bad-path":
        await RunCheck("no-such-folder/check", "hello.txt", expectedStatus: 200);
        break;
}

SurlExitCode stopCode = await server.StopAsync();
Console.WriteLine($"stopped: {stopCode}");
return 0;

// One test check: send a GET with har naming the file, compare the status, and say what the file holds.
// A failed check is what a test framework would report; the HAR is kept either way, to attach to the run.
async Task RunCheck(string name, string file, int expectedStatus)
{
    string harFile = $"{name}.har";
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{file}")
    {
        ExtensionOptions = [new("har", harFile)],
    };

    try
    {
        await using CurlClient client = CurlClient.Create();
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using (Stream body = response.Body)
        {
            await body.CopyToAsync(Stream.Null);
        }

        string verdict = response.StatusCode == expectedStatus
            ? "check passed"
            : $"check failed: expected {expectedStatus}, got {response.StatusCode}";
        Console.WriteLine($"{name}: {verdict}");
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{name}: {failure.Code}: {failure.Message}");
    }

    DescribeHar(harFile);
}

// Nothing listens on this address, so the request cannot connect.
async Task RunRefused()
{
    var request = new CurlRequest(HttpMethod.Get, "http://127.0.0.1:1/hello.txt")
    {
        ExtensionOptions = [new("har", "refused.har")],
    };

    try
    {
        await using CurlClient client = CurlClient.Create();
        await client.SendAsync(request, CancellationToken.None);
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"refused: {failure.Code}");
    }

    DescribeHar("refused.har");
}

static void DescribeHar(string harFile)
{
    if (!File.Exists(harFile))
    {
        Console.WriteLine($"  {harFile}: not written");
        return;
    }

    using JsonDocument document = JsonDocument.Parse(File.ReadAllText(harFile));
    JsonElement log = document.RootElement.GetProperty("log");
    JsonElement[] entries = log.GetProperty("entries").EnumerateArray().ToArray();
    Console.WriteLine($"  {harFile}: HAR {log.GetProperty("version").GetString()} by {log.GetProperty("creator").GetProperty("name").GetString()}, {entries.Length} {(entries.Length == 1 ? "entry" : "entries")}");

    foreach (JsonElement entry in entries)
    {
        JsonElement request = entry.GetProperty("request");
        JsonElement response = entry.GetProperty("response");
        string path = new Uri(request.GetProperty("url").GetString()!).AbsolutePath;
        Console.WriteLine($"  {request.GetProperty("method").GetString()} {path}, status {response.GetProperty("status").GetInt32()}");

        string? text = response.GetProperty("content").TryGetProperty("text", out JsonElement bodyText)
            ? bodyText.GetString()
            : null;
        if (!string.IsNullOrEmpty(text))
        {
            Console.WriteLine($"  body: {text.TrimEnd()}");
        }
    }
}
