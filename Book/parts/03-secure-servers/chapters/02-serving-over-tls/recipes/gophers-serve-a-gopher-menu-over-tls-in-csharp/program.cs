// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# file-based app: `dotnet run program.cs -- trusted`. Package versions are the book's
// pins in Book/build/packages.yml; build/pin.py rewrites these lines, and lint checks they match.
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Tls;
using Surl.Api;

// How the client treats the certificate: trusted (names it as the one to trust), untrusted (names
// nothing), wrong-name (trusts it but reaches the server as localhost), or skip (checks nothing).
string mode = args[0];

// The server, in-process: a menu of one file over gophers://. CertificateFile and KeyFile are
// --cert and --key; ListDirectories is --list-directories, which makes the empty selector a menu.
var options = new SurlServerOptions
{
    ListenUrls = { "gophers://127.0.0.1:0" },
    CertificateFile = "server.pem",
    KeyFile = "server.key",
    ListDirectories = true,
};
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();

await using SurlServer server = await SurlServer.StartAsync(options);

CurlTlsPeerOptions tls = mode switch
{
    "skip" => new CurlTlsPeerOptions { VerifyPeer = false },
    "untrusted" => new CurlTlsPeerOptions(),
    _ => new CurlTlsPeerOptions { CertificateAuthorityFile = "server.pem" },
};

string host = mode == "wrong-name" ? "localhost" : "127.0.0.1";
var request = new CurlRequest(HttpMethod.Get, $"gophers://{host}:{server.BoundUrl.Port}/");
await using CurlClient client = CurlClient.Create(new CurlClientOptions { Tls = new CurlTlsOptions { Origin = tls } });
try
{
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string menu = await new StreamReader(body, Encoding.UTF8).ReadToEndAsync();

    // The menu line carries the port, which changes on every run: print the line without it.
    string firstLine = menu.Split("\r\n")[0];
    Console.WriteLine(firstLine.Replace($"\t{server.BoundUrl.Port}", "\tPORT"));
}
catch (CurlException refusal)
{
    Console.WriteLine($"refused: curl code {(int)refusal.Code} {refusal.Code}");
    return 60;
}

return 0;
