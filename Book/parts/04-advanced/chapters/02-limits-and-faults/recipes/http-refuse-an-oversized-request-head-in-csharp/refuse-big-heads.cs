// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Serves a file with Surl.Api under a 1 KiB request-head limit and fetches it with Curl.Api,
// carrying a cookie of the length given. Run: dotnet run refuse-big-heads.cs -- [length] [limit]
//   length   how many x characters follow session= in the Cookie header (1200 if not given)
//   limit    the largest request head in bytes (1024 if not given), or the word
//            default to leave surl's own limit in place
#:package Surly.Surl.Api@0.1.16
#:package Surly.Curl.Api@0.4.0-preview.13

using Curl.Api;
using Surl.Api;

int cookieLength = args.Length > 0 ? int.Parse(args[0]) : 1200;
string limit = args.Length > 1 ? args[1] : "1024";

// The server: one file in memory. A null MaxRequestHeadBytes is surl's own limit.
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    MaxRequestHeadBytes = limit == "default" ? null : int.Parse(limit),
};
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();

await using SurlServer server = await SurlServer.StartAsync(options);

// The client: one GET whose Cookie header is session= and then that many x characters.
await using CurlClient client = CurlClient.Create();
var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}hello.txt")
{
    Headers = [new("Cookie", "session=" + new string('x', cookieLength))],
};
CurlResponse response = await client.SendAsync(request, CancellationToken.None);
Console.WriteLine($"{response.StatusCode} {response.ReasonPhrase}");

// A 431 is an answer, not an exception: read what came with it.
await using Stream body = response.Body;
string text = await new StreamReader(body).ReadToEndAsync();
if (response.StatusCode == 200)
{
    Console.Write(text);
}
else
{
    string connection = response.Headers.FirstOrDefault(h => h.Key.Equals("Connection", StringComparison.OrdinalIgnoreCase)).Value ?? "(none)";
    Console.WriteLine($"body: {text.Length} bytes, Connection: {connection}");
}

// Like curl -f: 22 for an error status, 0 otherwise.
return response.StatusCode >= 400 ? 22 : 0;
