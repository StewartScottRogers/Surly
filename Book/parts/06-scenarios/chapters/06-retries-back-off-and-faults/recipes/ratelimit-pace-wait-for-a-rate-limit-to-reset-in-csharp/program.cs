// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Sends three requests to an API with a quota of two requests in each window of three seconds,
// with Curl.Api asked to pace them by the server's RateLimit fields (curl --ratelimit-pace).
// Run: dotnet run program.cs -- [scenario]
//   paced         three requests on one client, pacing on (the default)
//   unpaced       the same, pacing not asked for
//   no-t          pacing on, against an API whose RateLimit gives no t, only the policy's w
//   other-client  pacing on, but the third request goes through a second client
//   surl          pacing on, against a Surl.Api server that sends no RateLimit field
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Net;
using System.Net.Sockets;
using System.Text;
using Curl.Api;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "paced";

if (scenario == "surl")
{
    return await AskSurlServerAsync();
}

int port = FindFreePort();
using QuotaApi quotaApi = QuotaApi.Start(port);
string path = scenario == "no-t" ? "no-t" : "api";
string url = $"http://127.0.0.1:{port}/{path}";

bool isPacingRequested = scenario != "unpaced";
await using CurlClient firstClient = CurlClient.Create();
await using CurlClient secondClient = CurlClient.Create();

for (int requestNumber = 1; requestNumber <= 3; requestNumber++)
{
    bool isThirdOnSecondClient = scenario == "other-client" && requestNumber == 3;
    CurlClient client = isThirdOnSecondClient ? secondClient : firstClient;
    string answer = await AskAsync(client, url, isPacingRequested);
    Console.Write(answer);
}

return 0;

// One request. The extension option is named as `curl --extended-help` names it; a flag has no value.
static async Task<string> AskAsync(CurlClient client, string url, bool isPacingRequested)
{
    var request = new CurlRequest(HttpMethod.Get, url)
    {
        ExtensionOptions = isPacingRequested ? [new("ratelimit-pace", null)] : [],
    };

    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    return await new StreamReader(body).ReadToEndAsync();
}

// Surl keeps no quota and sends no RateLimit field, so pacing has nothing to hold on.
async Task<int> AskSurlServerAsync()
{
    var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
    options.Files["page.txt"] = "The page you asked for.\n"u8.ToArray();
    await using SurlServer server = await SurlServer.StartAsync(options);
    await using CurlClient client = CurlClient.Create();
    for (int requestNumber = 1; requestNumber <= 2; requestNumber++)
    {
        Console.Write(await AskAsync(client, $"{server.BoundUrl}page.txt", isPacingRequested: true));
    }

    return 0;
}

static int FindFreePort()
{
    var listener = new TcpListener(IPAddress.Loopback, 0);
    listener.Start();
    int port = ((IPEndPoint)listener.Server.LocalEndPoint!).Port;
    listener.Stop();
    return port;
}

// An API with a quota: two requests in each window of three seconds, and RateLimit-Policy and
// RateLimit (draft-ietf-httpapi-ratelimit-headers) on every answer. /api sends the seconds left
// in the window as t; /no-t leaves t out. A request past the quota is refused with 429.
sealed class QuotaApi : IDisposable
{
    private const int Quota = 2;
    private const int WindowSeconds = 3;

    private readonly HttpListener listener = new();
    private readonly object windowLock = new();
    private int windowNumber;
    private DateTime windowStart = DateTime.MinValue;
    private int used = Quota;

    public static QuotaApi Start(int port)
    {
        var api = new QuotaApi();
        api.listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        api.listener.Start();
        _ = api.ServeAsync();
        return api;
    }

    public void Dispose() => listener.Close();

    private async Task ServeAsync()
    {
        while (listener.IsListening)
        {
            HttpListenerContext context;
            try
            {
                context = await listener.GetContextAsync();
            }
            catch (Exception stopped) when (stopped is HttpListenerException or ObjectDisposedException)
            {
                return;
            }

            Answer(context);
        }
    }

    private void Answer(HttpListenerContext context)
    {
        bool isRefused;
        int requestsLeft;
        int secondsLeft;
        int currentWindow;
        int currentUsed;
        lock (windowLock)
        {
            DateTime now = DateTime.UtcNow;
            if (now >= windowStart.AddSeconds(WindowSeconds))
            {
                windowNumber++;
                windowStart = now;
                used = 0;
            }

            isRefused = used >= Quota;
            if (!isRefused)
            {
                used++;
            }

            requestsLeft = Quota - used;
            secondsLeft = Math.Max(1, (int)Math.Ceiling((windowStart.AddSeconds(WindowSeconds) - now).TotalSeconds));
            currentWindow = windowNumber;
            currentUsed = used;
        }

        string rateLimit = $"\"default\";r={requestsLeft}";
        if (context.Request.Url!.AbsolutePath == "/api")
        {
            rateLimit += $";t={secondsLeft}";
        }

        string text = isRefused
            ? "429 quota used up\n"
            : $"200 window {currentWindow}, request {currentUsed}\n";
        byte[] body = Encoding.ASCII.GetBytes(text);
        context.Response.StatusCode = isRefused ? 429 : 200;
        context.Response.ContentType = "text/plain";
        context.Response.Headers["RateLimit-Policy"] = $"\"default\";q={Quota};w={WindowSeconds}";
        context.Response.Headers["RateLimit"] = rateLimit;
        context.Response.ContentLength64 = body.Length;
        context.Response.OutputStream.Write(body);
        context.Response.Close();
    }
}
