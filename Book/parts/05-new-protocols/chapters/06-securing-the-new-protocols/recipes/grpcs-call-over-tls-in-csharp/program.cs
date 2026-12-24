// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Hosts gRPC over TLS with Surl.Api and calls it with Curl.Api: trusted, untrusted, the wrong host
// name, the wrong password, the same login over plain grpc, and an empty request.
// Run: dotnet run program.cs [-- case]   (case: trusted, the default, untrusted, wrong-name, wrong-password,
//                                         in-clear, empty, no-certificate)
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text.Json.Nodes;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Authentication;
using Curl.Api.Options.Tls;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "trusted";

// The server: gRPC over TLS with the certificate setup made, and one account.
// server.pem and server.key are read from the working directory.
var options = new SurlServerOptions
{
    ListenUrls = { scenario == "in-clear" ? "grpc://127.0.0.1:0" : "grpcs://127.0.0.1:0" },
    Accounts = { new SurlAccount("alice", "s3cret") },
};
if (scenario != "no-certificate")
{
    options.CertificateFile = "server.pem";
    options.KeyFile = "server.key";
}

SurlServer server;
try
{
    server = await SurlServer.StartAsync(options);
}
catch (SurlServerStartException refused)
{
    Console.WriteLine($"start refused: {refused.ExitCode} ({(int)refused.ExitCode})");
    return 1;
}

await using SurlServer runningServer = server;
string scheme = server.BoundUrl.Scheme;

// The client trusts server.pem as its certificate authority, unless the case is untrusted.
string? certificateAuthorityFile = scenario == "untrusted" ? null : "server.pem";
var originTrust = new CurlTlsPeerOptions { CertificateAuthorityFile = certificateAuthorityFile };
await using CurlClient client = CurlClient.Create(new CurlClientOptions { Tls = new CurlTlsOptions { Origin = originTrust } });

string host = scenario == "wrong-name" ? "localhost" : "127.0.0.1";
string echoUrl = $"{scheme}://{host}:{server.BoundUrl.Port}/surl.test.Echo/Echo";
string password = scenario == "wrong-password" ? "wrong" : "s3cret";
var echoRequest = new CurlRequest(HttpMethod.Get, echoUrl)
{
    Authentication = new CurlAuthenticationOptions { UserName = "alice", Password = password },
};
if (scenario != "empty")
{
    // A POST's body is the request message, as JSON; a GET sends the empty message.
    echoRequest = echoRequest with { Method = HttpMethod.Post, Body = "{\"message\":\"hello\"}"u8.ToArray() };
}

try
{
    CurlResponse response = await client.SendAsync(echoRequest, CancellationToken.None);
    await using Stream body = response.Body;
    string replyJson = await new StreamReader(body).ReadToEndAsync();
    // ToJsonString writes the reply on one line.
    string reply = JsonNode.Parse(replyJson)!.ToJsonString();
    Console.WriteLine($"{scheme}: reply {reply}");
    return 0;
}
catch (CurlException refused)
{
    Console.WriteLine($"{scheme}: CurlException {refused.Code} ({(int)refused.Code})");
    Console.WriteLine(refused.Message);
    return (int)refused.Code;
}
