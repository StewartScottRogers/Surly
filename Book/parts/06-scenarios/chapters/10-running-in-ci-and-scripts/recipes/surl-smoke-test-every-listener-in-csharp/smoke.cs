// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Stands up a test environment in-process, HTTP, FTP, SMTP and IMAP on one server, and
// smoke-tests every listener before the suite would run: one request each, failing fast.
// Run: dotnet run smoke.cs [-- all|hung|gone]
//   all   every listener of the environment (the default)
//   hung  HTTP, then a listener that accepts but never answers, then IMAP
//   gone  a URL whose server has stopped, then FTP
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;
using Curl.Api.Codes;
using Curl.Api.Errors;
using Surl.Api;

string mode = args.Length > 0 ? args[0] : "all";

// The environment: four listeners on free ports over one store, recording every exchange.
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0", "ftp://127.0.0.1:0", "smtp://127.0.0.1:0", "imap://127.0.0.1:0" },
    MailDomains = { "example.com" },
    Mailboxes = { "app@example.com:secret" },
    RecordExchanges = true,
};
options.Files["health.txt"] = "ok\n"u8.ToArray();
await using SurlServer environment = await SurlServer.StartAsync(options);
Uri httpUrl = environment.BoundUrls[0];
Uri ftpUrl = environment.BoundUrls[1];
Uri imapUrl = environment.BoundUrls[3];

if (mode == "hung")
{
    return await SmokeWithAHungListenerAsync(httpUrl, imapUrl);
}

if (mode == "gone")
{
    Uri goneUrl = await UrlOfAStoppedServerAsync();
    return await SmokeAsync(goneUrl, ftpUrl);
}

int smokeExitCode = await SmokeAsync([.. environment.BoundUrls]);
PrintTheExchangesPerScheme(environment);
return smokeExitCode;

// An SMTP listener that holds every connection for a minute before it says anything.
static async Task<int> SmokeWithAHungListenerAsync(Uri httpUrl, Uri imapUrl)
{
    var hungOptions = new SurlServerOptions { ListenUrls = { "smtp://127.0.0.1:0" } };
    hungOptions.Faults.Add(SurlFault.Delay(TimeSpan.FromMinutes(1)));
    await using SurlServer hung = await SurlServer.StartAsync(hungOptions);
    return await SmokeAsync(httpUrl, hung.BoundUrl, imapUrl);
}

// A server that was started and stopped: nothing listens at its URL any more.
static async Task<Uri> UrlOfAStoppedServerAsync()
{
    SurlServer stopped = await SurlServer.StartAsync(new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } });
    Uri goneUrl = stopped.BoundUrl;
    await stopped.DisposeAsync();
    return goneUrl;
}

// What the server saw: one exchange per listener.
static void PrintTheExchangesPerScheme(SurlServer environmentServer)
{
    IEnumerable<string> exchangesPerScheme = environmentServer.Exchanges
        .GroupBy(exchange => exchange.Scheme)
        .Select(schemeGroup => $"{schemeGroup.Key} {schemeGroup.Count()}");
    Console.WriteLine("exchanges: " + string.Join(", ", exchangesPerScheme));
}

// One quick request to each URL in turn, in its own protocol: a GET over HTTP, a NOOP over the
// others. A listener passes if it answers at all, a refusal included. The first that does not
// answer within 3 seconds ends the check with curl's exit code; the rest are not tried.
static async Task<int> SmokeAsync(params Uri[] urls)
{
    foreach (Uri url in urls)
    {
        HttpMethod request = url.Scheme == "http" ? HttpMethod.Get : new HttpMethod("NOOP");
        try
        {
            await using CurlClient client = CurlClient.Create(new CurlClientOptions { Timeout = TimeSpan.FromSeconds(3) });
            CurlResponse response = await client.SendAsync(new CurlRequest(request, url.ToString()), CancellationToken.None);
            await response.Body.DisposeAsync();
            Console.WriteLine($"ok {url.Scheme}: {response.StatusCode}");
        }
        catch (CurlException failure) when (failure.Code is not (CurlCode.CouldntConnect or CurlCode.OperationTimedOut))
        {
            Console.WriteLine($"ok {url.Scheme}: refused, {failure.Code} ({(int)failure.Code})");
        }
        catch (CurlException failure)
        {
            Console.WriteLine($"FAIL {url}: {failure.Code} ({(int)failure.Code})");
            return (int)failure.Code;
        }
    }

    return 0;
}
