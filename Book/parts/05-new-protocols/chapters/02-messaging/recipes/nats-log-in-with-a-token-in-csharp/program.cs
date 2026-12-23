// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Logs in to an in-process NATS server with a token, with Surl.Api for the server and Curl.Api for the client, and reads
// the server's log for what it did with the token. Run: dotnet run program.cs [-- case]
//   (no argument)  a server that takes anonymous clients accepts a token unchecked
//   clear          a token over nats://, no loosening: refused
//   clear-log      the log's reason for that
//   loose          AllowPlaintextAuthentication, a wrong token: refused
//   loose-log      the log's reason for that
//   loose-right    AllowPlaintextAuthentication, the token the server holds: accepted
//   tls-wrong      natss://, a wrong token
//   tls-none       natss://, no token
//   untrusted      natss://, no trusted certificate
//   wrong-scheme   nats:// to a natss server
//   masked         the natss server's log shows the token masked
//   not-in-log     and nowhere else
//   right          natss://, the token the server holds
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text.RegularExpressions;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Authentication;
using Curl.Api.Options.Tls;
using Surl.Api;
using Surl.Output;

string caseName = args.Length > 0 ? args[0] : "solution";
const string Token = "tok123";
const string WrongToken = "wrong";
bool isOverTls = caseName is "tls-wrong" or "tls-none" or "untrusted" or "wrong-scheme" or "masked" or "not-in-log" or "right";
bool shouldReadTheLog = caseName is "clear-log" or "loose-log" or "masked" or "not-in-log";

// The server: the token is an account with no name. Its verbose log is kept, for the claims about what it did.
var serverLog = new StringWriter();
await using SurlServer server = await SurlServer.StartAsync(ServerOptions());
string serverUrl = server.BoundUrls[0].ToString();

// The client. --ssl-no-revoke is SslOptions.NoRevoke: the Windows build needs it with this certificate.
var trustedCertificate = new CurlTlsPeerOptions { CertificateAuthorityFile = "server.pem", SslOptions = SslOptions.NoRevoke };
await using CurlClient trustingClient = CurlClient.Create(new CurlClientOptions { Tls = new CurlTlsOptions { Origin = trustedCertificate } });
await using CurlClient bareClient = CurlClient.Create();

await PublishForCaseAsync();

if (!shouldReadTheLog)
{
    return 0;
}

// The log is read once the server has stopped, when every line of every exchange is in it.
await server.DisposeAsync();
string[] logLines = serverLog.ToString().Split('\n');
PrintFromTheLog(logLines);
return 0;

SurlServerOptions ServerOptions()
{
    var serverOptions = new SurlServerOptions
    {
        ListenUrls = { isOverTls ? "natss://127.0.0.1:0" : "nats://127.0.0.1:0" },
        Log = TextWriter.Synchronized(serverLog),
        LogLevel = LogLevel.Verbose,
    };
    if (caseName == "solution")
    {
        serverOptions.AllowAnonymous = true;
    }
    else
    {
        serverOptions.Accounts.Add(new SurlAccount("", Token));
    }

    serverOptions.AllowPlaintextAuthentication = caseName is "loose" or "loose-log" or "loose-right";
    if (isOverTls)
    {
        serverOptions.CertificateFile = "server.pem";
        serverOptions.KeyFile = "server.key";
    }

    return serverOptions;
}

async Task PublishForCaseAsync()
{
    switch (caseName)
    {
        case "clear":
        case "clear-log":
            await PublishAsync(bareClient, serverUrl, Token);
            break;
        case "loose":
        case "loose-log":
            await PublishAsync(bareClient, serverUrl, WrongToken);
            break;
        case "loose-right":
            await PublishAsync(bareClient, serverUrl, Token);
            break;
        case "tls-wrong":
            await PublishAsync(trustingClient, serverUrl, WrongToken);
            break;
        case "tls-none":
            await PublishAsync(trustingClient, serverUrl, null);
            break;
        case "untrusted":
            await PublishAsync(bareClient, serverUrl, Token);
            break;
        case "wrong-scheme":
            await PublishAsync(trustingClient, serverUrl.Replace("natss://", "nats://"), Token);
            break;
        case "masked":
            await PublishAsync(trustingClient, serverUrl, WrongToken);
            break;
        case "not-in-log":
        case "right":
            await PublishAsync(trustingClient, serverUrl, Token);
            break;
        default:
            await PublishAsync(bareClient, serverUrl, Token);
            break;
    }
}

void PrintFromTheLog(string[] lines)
{
    switch (caseName)
    {
        case "clear-log":
        case "loose-log":
            Console.WriteLine(RefusalReason(lines));
            break;
        case "masked":
            string connectLine = lines.First(line => line.Contains("auth_token"));
            Console.WriteLine(Regex.Match(connectLine, "\"auth_token\":\"[^\"]*\"").Value);
            break;
        default:
            int linesWithTheToken = lines.Count(line => line.Contains(Token));
            Console.WriteLine($"lines with the token: {linesWithTheToken}");
            break;
    }
}

// A login is a POST of a message to a subject; the token is the user name, with no password. A refusal is a CurlException.
static async Task PublishAsync(CurlClient client, string targetUrl, string? token)
{
    var request = new CurlRequest(HttpMethod.Post, targetUrl + "orders.new")
    {
        Authentication = token is null ? null : new CurlAuthenticationOptions { UserName = token },
        Body = CurlContent.FromBytes("paid"u8.ToArray()),
    };
    try
    {
        await client.SendAsync(request, CancellationToken.None);
        Console.WriteLine("published");
    }
    catch (CurlException failure)
    {
        Console.WriteLine(RefusalMessage(failure));
    }
}

// A TLS error's wording is the TLS library's, so only its code is shown.
static string RefusalMessage(CurlException failure)
{
    int errorCode = (int)failure.Code;
    bool isCertificateFailure = errorCode == 60;
    if (isCertificateFailure)
    {
        return $"refused: curl error {errorCode}";
    }

    return $"refused: curl error {errorCode}: {failure.Message}";
}

// The reason the server gives for a refused login, from its log: the word in brackets after "was refused".
static string RefusalReason(string[] lines)
{
    string refusalLine = lines.First(line => line.Contains("login was refused"));
    int openBracket = refusalLine.IndexOf('(');
    int closeBracket = refusalLine.IndexOf(')', openBracket);
    return refusalLine[(openBracket + 1)..closeBracket];
}
