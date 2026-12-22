// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Reads a fixture through Curl.Api. The reading code takes only a URL, so a test hands it a file://
// URL and production hands it an http:// one.
// Run: dotnet run program.cs [-- server|missing|host]
//   (no argument) read the fixture from a file:// URL
//   server        read the same bytes from an http:// URL served by Surl.Api
//   missing       read a file that is not there
//   host          read a file:// URL that names a host other than localhost
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

const string FixtureText = "hello from a file\n";

string scenario = args.Length > 0 ? args[0] : "file";

DirectoryInfo fixtureFolder = Directory.CreateTempSubdirectory("file-url-");
string fixturePath = Path.Combine(fixtureFolder.FullName, "hello.txt");
File.WriteAllText(fixturePath, FixtureText);

try
{
    await using CurlClient client = CurlClient.Create();
    var fixtureReader = new FixtureReader(client);

    switch (scenario)
    {
        case "file":
            string fixtureUrl = new Uri(fixturePath).AbsoluteUri;
            Console.Write($"file: {await fixtureReader.ReadTextAsync(fixtureUrl)}");
            break;
        case "server":
            await PrintTextFromServerAsync(fixtureReader);
            break;
        case "missing":
            string missingUrl = new Uri(Path.Combine(fixtureFolder.FullName, "missing.txt")).AbsoluteUri;
            await PrintFailureAsync("missing", () => fixtureReader.ReadTextAsync(missingUrl));
            break;
        case "host":
            await PrintFailureAsync("host", () => fixtureReader.ReadTextAsync("file://data/hello.txt"));
            break;
    }

    return 0;
}
finally
{
    fixtureFolder.Delete(true);
}

static async Task PrintTextFromServerAsync(FixtureReader fixtureReader)
{
    var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
    options.Files["hello.txt"] = "hello from a file\n"u8.ToArray();
    await using SurlServer server = await SurlServer.StartAsync(options);

    Console.Write($"server: {await fixtureReader.ReadTextAsync($"{server.BoundUrl}hello.txt")}");
}

static async Task PrintFailureAsync(string scenario, Func<Task<string>> read)
{
    try
    {
        await read();
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{scenario}: CurlException {(int)failure.Code} {failure.Code}");
    }
}

// The code under test. It knows nothing about where the URL points.
sealed class FixtureReader(CurlClient client)
{
    public async Task<string> ReadTextAsync(string url)
    {
        var request = new CurlRequest(HttpMethod.Get, url);
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        return await new StreamReader(body).ReadToEndAsync();
    }
}
