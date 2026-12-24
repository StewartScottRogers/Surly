// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Writes a file into an abfs Data Lake served by Surl.Api, in one process, over plain HTTP, and
// reads it back with Curl.Api. Run: dotnet run program.cs
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

// Two servers, each on its own files held in memory. The folder data is the file system data.
// lake takes uploads and holds the account key and a Bearer token.
// looseLake takes no uploads, holds only the token, and checks a token sent in clear.
await using SurlServer lake = await StartLakeAsync(
    allowsUploads: true, allowsTokensInClear: false, helloText: "hello from surl\n");
await using SurlServer looseLake = await StartLakeAsync(
    allowsUploads: false, allowsTokensInClear: true, helloText: "hello, token in clear\n");

await using CurlClient client = CurlClient.Create();
var sharedKey = new CurlAuthenticationOptions { UserName = "lake", Password = "c2VjcmV0" };
var wrongKey = new CurlAuthenticationOptions { UserName = "lake", Password = "d3Jvbmc=" };
var bearerToken = new CurlAuthenticationOptions { XOAuth2Bearer = "t0ken-abc" };
var noCredentials = new CurlAuthenticationOptions();

// The file system comes before the @ in the URL, then the path inside it.
await SendAsync("put", lake, HttpMethod.Put, "data@", "reports/note.txt", sharedKey,
    ContentOf("uploaded over abfs\n"));
await SendAsync("get", lake, HttpMethod.Get, "data@", "reports/note.txt", sharedKey);
SurlFileContents landed = await lake.Files.ReadAsync("/data/reports/note.txt");
Console.WriteLine($"store holds: [{Encoding.UTF8.GetString(landed.Bytes.Span).TrimEnd()}]");

await SendAsync("file in the store", lake, HttpMethod.Get, "data@", "hello.txt", sharedKey);
await SendAsync("wrong key", lake, HttpMethod.Get, "data@", "hello.txt", wrongKey);
await SendAsync("no credentials", lake, HttpMethod.Get, "data@", "hello.txt", noCredentials);
await SendAsync("token in clear", lake, HttpMethod.Get, "data@", "hello.txt", bearerToken);
await SendAsync("token in clear allowed", looseLake, HttpMethod.Get, "data@", "hello.txt", bearerToken);
await SendAsync("missing path", lake, HttpMethod.Get, "data@", "missing.txt", sharedKey);
await SendAsync("missing file system", lake, HttpMethod.Put, "nowhere@", "note.txt", sharedKey,
    ContentOf("uploaded over abfs\n"));
await SendAsync("no file system", lake, HttpMethod.Get, "", "hello.txt", sharedKey);
await SendAsync("uploads off", looseLake, HttpMethod.Put, "data@", "note.txt", bearerToken,
    ContentOf("uploaded over abfs\n"));
return 0;

// A server on a plain abfs listen URL, with an account key and a Bearer token.
Task<SurlServer> StartLakeAsync(bool allowsUploads, bool allowsTokensInClear, string helloText)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "abfs://127.0.0.1:0" },
        AllowUploads = allowsUploads,
        AllowPlaintextAuthentication = allowsTokensInClear,
    };
    if (allowsUploads)
    {
        options.Accounts.Add(new SurlAccount("lake", "c2VjcmV0"));
    }
    options.Accounts.Add(new SurlAccount("", "t0ken-abc"));
    options.Files["data/hello.txt"] = Encoding.UTF8.GetBytes(helloText);
    return SurlServer.StartAsync(options);
}

// A body to put, with its length.
CurlContent ContentOf(string text)
{
    byte[] bytes = Encoding.UTF8.GetBytes(text);
    return CurlContent.FromStream(new MemoryStream(bytes), bytes.Length);
}

// One request. BoundUrls[0] gives the port; the file system and its @ go before the host. A refusal
// throws CurlException; the program prints its code and the first line of its message.
async Task SendAsync(string label, SurlServer server, HttpMethod method, string fileSystemAndAt,
    string path, CurlAuthenticationOptions authentication, CurlContent? content = null)
{
    string url = $"abfs://{fileSystemAndAt}127.0.0.1:{server.BoundUrls[0].Port}/{path}";
    var request = new CurlRequest(method, url) { Authentication = authentication, Body = content };
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string bodyText = await new StreamReader(body).ReadToEndAsync();
        string[] bodyLines = bodyText.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Console.WriteLine($"{label}: {response.StatusCode} [{string.Join(", ", bodyLines)}]");
    }
    catch (CurlException failure)
    {
        string firstLineOfMessage = failure.Message.Split('\n')[0];
        Console.WriteLine($"{label}: CurlException {(int)failure.Code} {failure.Code}: {firstLineOfMessage}");
    }
}
