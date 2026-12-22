// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An MCP server over TLS that lists its tools only to a client with its token, in one .NET program.
// Run: dotnet run require-a-token.cs -- <case>
//   token        mcps, the certificate trusted, the token sent (the default)
//   call         the same, with a tools/call as the request's Body
//   call-none    the tools/call with no token
//   none         no token          wrong       another token
//   password     a user name and password instead of a token
//   untrusted    the token, but the certificate not trusted
//   plain        the token over plain mcp
//   plaintext    the same, with AllowPlaintextAuthentication
//   anonymous    mcps with AllowAnonymous, no token
//   no-cert      mcps with no certificate
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "token";
bool isPlainMcp = scenario is "plain" or "plaintext";
bool servesCertificate = !isPlainMcp && scenario != "no-cert";

// The server: one token (an account with an empty user name) and one password account.
var options = new SurlServerOptions
{
    ListenUrls = { isPlainMcp ? "mcp://127.0.0.1:0" : "mcps://127.0.0.1:0" },
    AllowPlaintextAuthentication = scenario == "plaintext",
    AllowAnonymous = scenario == "anonymous",
};
if (servesCertificate)
{
    options.CertificateFile = "server.pem";
    options.KeyFile = "server.key";
}

options.Accounts.Add(new SurlAccount("", "agent-token-1"));
options.Accounts.Add(new SurlAccount("alice", "secret"));
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();

SurlServer server;
try
{
    server = await SurlServer.StartAsync(options);
}
catch (SurlServerStartException refused)
{
    Console.WriteLine($"start refused: {refused.ExitCode} ({(int)refused.ExitCode})");
    Console.WriteLine(refused.Message);
    return (int)refused.ExitCode;
}

await using SurlServer runningServer = server;

// The client: trusts server.pem as its own authority, and logs in as the case says.
ReadOnlyMemory<byte>? certificateAuthority = File.ReadAllBytes("server.pem");
CurlAuthenticationOptions? login = LoginFor(scenario);
CurlTlsOptions? tls = scenario == "untrusted"
    ? null
    : new CurlTlsOptions { Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = certificateAuthority } };
await using CurlClient client = CurlClient.Create(new CurlClientOptions
{
    Authentication = login,
    Tls = tls,
});

try
{
    // A request to /mcp with no Body lists the tools, one line each; a Body is sent as a tools/call.
    string toolsUrl = $"{server.BoundUrl}mcp";
    bool callsReadFile = scenario is "call" or "call-none";
    CurlRequest request = callsReadFile
        ? ReadFileCall(toolsUrl)
        : new CurlRequest(HttpMethod.Get, toolsUrl);
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string answer = await new StreamReader(body).ReadToEndAsync();
    Console.Write(answer);
    return 0;
}
catch (CurlException refused)
{
    Console.WriteLine($"refused: {refused.Code} ({(int)refused.Code}): {refused.Message}");
    return (int)refused.Code;
}

static CurlAuthenticationOptions? LoginFor(string scenario) => scenario switch
{
    "none" or "call-none" or "anonymous" => null,
    "wrong" => new CurlAuthenticationOptions { XOAuth2Bearer = "agent-token-2" },
    "password" => new CurlAuthenticationOptions { UserName = "alice", Password = "secret" },
    _ => new CurlAuthenticationOptions { XOAuth2Bearer = "agent-token-1" },
};

static CurlRequest ReadFileCall(string toolsUrl) => new CurlRequest(HttpMethod.Post, toolsUrl)
{
    Body = "{\"name\":\"read_file\",\"arguments\":{\"path\":\"hello.txt\"}}"u8.ToArray(),
};
