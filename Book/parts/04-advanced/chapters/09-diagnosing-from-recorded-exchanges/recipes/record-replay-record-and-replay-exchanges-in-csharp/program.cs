// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Records one exchange through Curl.Api against an in-process Surl.Api server, then replays it with no
// server running. The URL names surl.test, a host that does not exist (RFC 6761 reserves .test), so
// only a replay can answer it. ConnectTo (--connect-to) sends the recording run to the server.
// Run: dotnet run program.cs [-- <scenario>]
//   record       fetch hello.txt from the server and record it in the folder rec (the default)
//   replay       fetch the same URL from the folder rec, with no server
//   no-replay    fetch the same URL with no --replay and no server
//   not-recorded replay a URL the folder does not hold
//   head         replay the recorded URL with HEAD, a method the folder does not hold
//   record-404   record a 404 the server answers: a response, so it is recorded
//   replay-404   replay that 404, with no server
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

const string RecordedUrl = "http://surl.test/hello.txt";
const string MissingUrl = "http://surl.test/missing.txt";
string scenario = args.Length > 0 ? args[0] : "record";

if (scenario == "record" || scenario == "record-404")
{
    var serverOptions = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, RecordExchanges = true };
    serverOptions.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
    await using SurlServer server = await SurlServer.StartAsync(serverOptions);

    // record is curl's --record, named as curl --extended-help names it.
    const string folder = "rec";
    string url = scenario == "record" ? RecordedUrl : MissingUrl;
    var request = new CurlRequest(HttpMethod.Get, url)
    {
        ExtensionOptions = [new("record", folder)],
        Network = new CurlNetworkOptions { ConnectTo = [$"surl.test:80:127.0.0.1:{server.BoundUrl.Port}"] },
    };
    await Send(request);
    Console.WriteLine($"files in {folder}: {FilesIn(folder)}");
    Console.WriteLine($"requests the server received: {server.Exchanges.Count}");
    Console.WriteLine($"stopped: {await server.StopAsync()}");
    return 0;
}

(HttpMethod method, string replayUrl, string folderToReplay) = scenario switch
{
    "replay" => (HttpMethod.Get, RecordedUrl, "rec"),
    "no-replay" => (HttpMethod.Get, RecordedUrl, ""),
    "not-recorded" => (HttpMethod.Get, "http://surl.test/second.txt", "rec"),
    "replay-404" => (HttpMethod.Get, MissingUrl, "rec"),
    "head" => (HttpMethod.Head, RecordedUrl, "rec"),
    _ => throw new ArgumentException($"unknown scenario {scenario}"),
};
List<KeyValuePair<string, string?>> options = folderToReplay == "" ? [] : [new("replay", folderToReplay)];
await Send(new CurlRequest(method, replayUrl) { ExtensionOptions = [.. options] });
return 0;

static async Task Send(CurlRequest request)
{
    try
    {
        await using CurlClient client = CurlClient.Create();
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string text = await new StreamReader(body).ReadToEndAsync();
        Console.WriteLine($"status {(int)response.StatusCode}, body {text.Length} characters: {text.TrimEnd()}");
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{failure.Code}: {failure.Message}");
    }
}

static string FilesIn(string folder) =>
    Directory.Exists(folder)
        ? string.Join(", ", Directory.GetFiles(folder).Select(Path.GetFileName).Order(StringComparer.Ordinal))
        : "(no folder)";
