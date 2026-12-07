// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// One account file for four protocols: Surl.Api serves HTTPS, FTPS, IMAPS and MQTTS from users.txt,
// and Curl.Api logs in on each. Run: dotnet run program.cs -- alice s3cret [users-file]
#:package Surly.Surl.Api@0.1.18
#:package Surly.Curl.Api@0.4.0-preview.13

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Authentication;
using Surl.Api;

string user = args[0];
string password = args[1];
string userFile = args.Length > 2 ? args[2] : "users.txt";

// One server, four listeners, one account file. An account given in code adds to the file's.
var options = new SurlServerOptions
{
    ListenUrls = { "https://127.0.0.1:0", "ftps://127.0.0.1:0", "imaps://127.0.0.1:0", "mqtts://127.0.0.1:0" },
    UserFile = userFile,
    Accounts = { new SurlAccount("carol", "c4rol") },
    CertificateFile = "server.pem",
    KeyFile = "server.key",
    Topics = { "t/#;retain" },
};
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();

SurlServer server;
try
{
    server = await SurlServer.StartAsync(options);
}
catch (SurlServerStartException refusal)
{
    // A file that cannot be used stops the start, before anything listens.
    Console.WriteLine($"start refused: {refusal.Message}");
    return 1;
}

await using (server)
{
    await LogInOnEveryListener();
}

return 0;

async Task LogInOnEveryListener()
{
    // The client: the same login on every listener, and the certificate to trust (curl -u, --cacert).
    var trustTheServerCertificate = new CurlTlsPeerOptions { CertificateAuthorityFile = "server.pem" };
    var clientOptions = new CurlClientOptions { Tls = new CurlTlsOptions { Origin = trustTheServerCertificate } };
    await using CurlClient client = CurlClient.Create(clientOptions);
    var login = new CurlAuthenticationOptions { UserName = user, Password = password };

    string httpsUrl = server.BoundUrls[0].ToString();
    string ftpsUrl = server.BoundUrls[1].ToString();
    string imapsUrl = server.BoundUrls[2].ToString();
    string mqttsUrl = server.BoundUrls[3].ToString();

    Console.WriteLine($"https: {await Try(FetchOverHttps)}");
    Console.WriteLine($"ftps: {await Try(FetchOverFtps)}");
    Console.WriteLine($"imaps: {await Try(ListMailboxesOverImaps)}");
    string publishOutcome = await Try(PublishOverMqtts);
    Console.WriteLine($"mqtts: {publishOutcome}");

    bool wasPublished = publishOutcome == "published";
    SurlRetainedMessage? kept = wasPublished ? await WaitForRetainedLamp() : null;
    string retained = kept is null ? "nothing" : Encoding.UTF8.GetString(kept.Payload.Span);
    Console.WriteLine($"retained: {retained}");

    async Task<string> FetchOverHttps()
    {
        CurlResponse response = await Send(new CurlRequest(HttpMethod.Get, httpsUrl + "hello.txt") { Authentication = login });
        string body = await Read(response);
        return $"{response.StatusCode} {body.Trim()}".Trim();
    }

    async Task<string> FetchOverFtps()
    {
        CurlResponse response = await Send(new CurlRequest(HttpMethod.Get, ftpsUrl + "hello.txt") { Authentication = login });
        string body = await Read(response);
        return body.Trim();
    }

    async Task<string> ListMailboxesOverImaps()
    {
        CurlResponse response = await Send(new CurlRequest(HttpMethod.Get, imapsUrl) { Authentication = login });
        string mailboxList = await Read(response);
        bool isInboxListed = mailboxList.Contains("INBOX");
        return isInboxListed ? "INBOX listed" : "no INBOX";
    }

    async Task<string> PublishOverMqtts()
    {
        var publish = new CurlRequest(HttpMethod.Post, mqttsUrl + "t/lamp")
        {
            Body = CurlContent.FromBytes("on"u8.ToArray()),
            Authentication = login,
        };
        await Send(publish);
        return "published";
    }

    // The broker keeps what the login let through. A QoS 0 publish is not acknowledged, so the
    // client returns before the broker has stored it: wait for it, a moment at most.
    async Task<SurlRetainedMessage?> WaitForRetainedLamp()
    {
        for (int attempt = 0; attempt < 50; attempt++)
        {
            SurlRetainedMessage? retainedLamp = await server.Messages.ReadRetainedAsync("t/lamp", CancellationToken.None);
            if (retainedLamp is not null)
            {
                return retainedLamp;
            }

            await Task.Delay(100);
        }

        return null;
    }

    Task<CurlResponse> Send(CurlRequest request) => client.SendAsync(request, CancellationToken.None);
}

static async Task<string> Read(CurlResponse response)
{
    await using Stream stream = response.Body;
    return await new StreamReader(stream).ReadToEndAsync();
}

// The answer, or the CurlException's code: a refused FTPS, IMAPS or MQTTS login throws.
static async Task<string> Try(Func<Task<string>> call)
{
    try
    {
        return await call();
    }
    catch (CurlException failure)
    {
        return $"CurlException {(int)failure.Code} {failure.Code}";
    }
}
