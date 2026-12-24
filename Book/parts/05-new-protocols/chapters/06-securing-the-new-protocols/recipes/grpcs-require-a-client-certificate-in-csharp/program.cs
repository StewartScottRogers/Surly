// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A gRPC server that requires a client certificate (Surl.Api), and a caller that presents one or not (Curl.Api).
// Run: dotnet run program.cs -- <server> <caller>
//   server  certificate-only (a certificate is enough), with-login (a certificate and an account),
//           no-way-in (a certificate, no account), unchecked (no certificate asked for)
//   caller  billing (the authority's certificate), stranger (another authority's), none
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text.Json.Nodes;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Authentication;
using Curl.Api.Options.Tls;
using Surl.Api;

const int HttpReturnedError = 22;
const string HandshakeFailure = "TLS handshake failed: ";
string serverKind = args[0];
string callerName = args[1];

var serverLog = new StringWriter();
await using SurlServer server = await SurlServer.StartAsync(ServerOptions());

var callerOptions = new CurlClientOptions
{
    Tls = new CurlTlsOptions { Origin = CallerTls() },
    Timeout = TimeSpan.FromSeconds(10),
};
await using CurlClient client = CurlClient.Create(callerOptions);
try
{
    CurlResponse response = await client.SendAsync(EchoCall(), CancellationToken.None);
    await using Stream body = response.Body;
    string replyJson = await new StreamReader(body).ReadToEndAsync();
    Console.WriteLine($"reply {JsonNode.Parse(replyJson)!.ToJsonString()}");
    return 0;
}
catch (CurlException refusal) when ((int)refusal.Code == HttpReturnedError)
{
    // The caller got through the handshake, and the server refused the call.
    Console.WriteLine(refusal.Message);
    return 1;
}
catch (CurlException)
{
    // The code of a refused handshake depends on the platform's TLS library, so the server's log says why.
    Console.WriteLine("refused in the handshake");
    Console.WriteLine($"server: {await HandshakeFailureInTheLogAsync()}");
    return 1;
}

// CaCertificateFile is --cacert: the authority a caller's certificate must come from. It is what makes the server ask.
SurlServerOptions ServerOptions()
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "grpcs://127.0.0.1:0" },
        CertificateFile = "server.pem",
        KeyFile = "server.key",
        CaCertificateFile = serverKind == "unchecked" ? null : "ca.pem",
        AllowAnonymous = serverKind is "certificate-only" or "unchecked",
        Log = TextWriter.Synchronized(serverLog),
    };
    if (serverKind == "with-login")
    {
        options.Accounts.Add(new SurlAccount("alice", "s3cret"));
    }

    return options;
}

// The caller trusts server.pem and presents its own certificate, if it has one, from a P12 file.
CurlTlsPeerOptions CallerTls()
{
    var trustTheServer = new CurlTlsPeerOptions { CertificateAuthorityFile = "server.pem" };
    string? certificateFile = callerName switch
    {
        "billing" => "client.p12",
        "stranger" => "stranger.p12",
        _ => null,
    };
    if (certificateFile is null)
    {
        return trustTheServer;
    }

    return trustTheServer with { Certificate = certificateFile, CertificateType = "P12", KeyPassword = "s3cret" };
}

// A POST's body is the request message, as JSON.
CurlRequest EchoCall()
{
    var call = new CurlRequest(HttpMethod.Post, $"{server.BoundUrl}surl.test.Echo/Echo")
    {
        Body = "{\"message\":\"hello\"}"u8.ToArray(),
    };
    bool shouldLogIn = serverKind == "with-login";
    if (!shouldLogIn)
    {
        return call;
    }

    return call with { Authentication = new CurlAuthenticationOptions { UserName = "alice", Password = "s3cret" } };
}

// The server writes its log on its own thread, so the line may come a little after the caller has failed.
async Task<string> HandshakeFailureInTheLogAsync()
{
    for (int attempt = 0; attempt < 50; attempt++)
    {
        string? failureLine = serverLog.ToString()
            .Split('\n')
            .FirstOrDefault(line => line.Contains(HandshakeFailure));
        if (failureLine is not null)
        {
            int reasonStart = failureLine.IndexOf(HandshakeFailure) + HandshakeFailure.Length;
            return failureLine[reasonStart..].TrimEnd();
        }

        await Task.Delay(100);
    }

    return "nothing in the log";
}
