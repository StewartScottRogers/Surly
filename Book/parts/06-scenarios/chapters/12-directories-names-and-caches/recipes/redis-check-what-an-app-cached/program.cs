// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of an app that caches what its origin sends: the app asks twice, and the test reads the server's own
// record, the origin's requests and the Redis keyspace, to prove the second answer came from the cache.
// Run: dotnet run program.cs [-- case]
//   (no argument)  two calls for one product: one origin request, one key
//   two-products   a second product is a miss of its own: two origin requests, two keys
//   key-gone       the key is deleted between calls, so the next call asks the origin again
//   not-found      the origin answers 404: nothing is cached
//   broken         an app that never writes its cache: the test's check fails
//   no-plaintext   the server keeps its default and refuses the app's password over Redis
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Diagnostics;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "twice";

// The origin and the cache, one server: two products as HTTP files, and Redis for the app's keys. The app's one
// account covers both, and its password crosses these plain listeners only when AllowPlaintextAuthentication says so.
var serverOptions = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0", "redis://127.0.0.1:0" },
    RecordExchanges = true,
    AllowPlaintextAuthentication = scenario != "no-plaintext",
};
serverOptions.Accounts.Add(new SurlAccount("app", "s3cret"));
serverOptions.Files["products/1.txt"] = "tea"u8.ToArray();
serverOptions.Files["products/2.txt"] = "coffee"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(serverOptions);

await using CurlClient client = CurlClient.Create();
string originUrl = server.BoundUrls[0].ToString();
string redisUrl = server.BoundUrls[1].ToString();
bool shouldAppWriteCache = scenario != "broken";
var app = new ProductApp(client, originUrl, redisUrl, shouldAppWriteCache);

// A first request through Curl.Api can take seconds to start; a harmless Redis read makes it before the test begins.
try
{
    await app.WarmUpAsync();
}
catch (CurlException refused)
{
    bool isWrongPassword = refused.Message.Contains("WRONGPASS");
    Console.WriteLine($"curl error {(int)refused.Code}, WRONGPASS in the message: {isWrongPassword}");
    return (int)refused.Code;
}

Console.WriteLine($"call 1: {await app.GetProductAsync("1")}");
int originRequestsAfterFirstCall = await ReportWhatTheServerSawAsync();

switch (scenario)
{
    case "two-products":
        Console.WriteLine($"call 2: {await app.GetProductAsync("2")}");
        await ReportWhatTheServerSawAsync();
        return 0;
    case "key-gone":
        await app.DeleteCachedProductAsync("1");
        Console.WriteLine($"key deleted: {await DescribeCacheKeysAsync()}");
        Console.WriteLine($"call 2: {await app.GetProductAsync("1")}");
        await ReportWhatTheServerSawAsync();
        return 0;
    case "not-found":
        Console.WriteLine($"call 2: {await app.GetProductAsync("9")}");
        await ReportWhatTheServerSawAsync();
        return 0;
    default:
        return await CheckSecondCallServedFromCacheAsync(originRequestsAfterFirstCall);
}

// The test: the origin must not be asked again, and the key must be there.
async Task<int> CheckSecondCallServedFromCacheAsync(int originRequestsAfterFirstCall)
{
    Console.WriteLine($"call 2: {await app.GetProductAsync("1")}");
    int originRequestsAfterSecondCall = await ReportWhatTheServerSawAsync();
    bool isOriginAskedOnce = originRequestsAfterSecondCall == originRequestsAfterFirstCall;
    bool wasServedFromCache = isOriginAskedOnce && await DescribeCacheKeysAsync() != "none";
    Console.WriteLine($"second call served from the cache: {wasServedFromCache}");
    return wasServedFromCache ? 0 : 1;
}

// The test's own proof: what the origin was asked, and what the cache holds.
async Task<int> ReportWhatTheServerSawAsync()
{
    int originRequests = await CountOriginRequestsAsync();
    Console.WriteLine($"origin requests: {originRequests}");
    Console.WriteLine($"cache keys: {await DescribeCacheKeysAsync()}");
    return originRequests;
}

// The origin's requests so far, from the server's own record of its HTTP connections: the bytes it received,
// one "GET /products/" for each request. The client keeps its connection open, so the record is read until it
// holds as many responses as requests, and at most 10 s.
async Task<int> CountOriginRequestsAsync()
{
    var httpExchanges = new SurlEventQuery { Scheme = "http" };
    var waited = Stopwatch.StartNew();
    int requests = 0;
    while (waited.Elapsed.TotalSeconds < 10)
    {
        IReadOnlyList<SurlExchangeRecord> exchanges = server.FindExchanges(httpExchanges);
        requests = exchanges.Sum(exchange => CountOccurrences(exchange.Received, "GET /products/"));
        int responses = exchanges.Sum(exchange => CountOccurrences(exchange.Sent, "HTTP/1.1 "));
        if (requests == responses)
        {
            break;
        }

        await Task.Delay(100);
    }

    return requests;
}

static int CountOccurrences(ReadOnlyMemory<byte> bytes, string wanted)
{
    string text = Encoding.ASCII.GetString(bytes.Span);
    return text.Split(wanted).Length - 1;
}

// The keyspace with no client: each key, its value, and whether it will expire.
async Task<string> DescribeCacheKeysAsync()
{
    SurlKeyPage page = await server.Keys.ListAsync("cache:*", null, 100, 0);
    if (page.Keys.Count == 0)
    {
        return "none";
    }

    IEnumerable<SurlKeyInfo> keysInOrder = page.Keys.OrderBy(key => key.Key);
    var descriptions = new List<string>();
    foreach (SurlKeyInfo key in keysInOrder)
    {
        descriptions.Add(await DescribeCacheKeyAsync(key.Key));
    }

    return string.Join("; ", descriptions);
}

async Task<string> DescribeCacheKeyAsync(string key)
{
    SurlKeyContents contents = await server.Keys.GetAsync(key, 0);
    double secondsLeft = (contents.Info.ExpiresAt!.Value - DateTimeOffset.UtcNow).TotalSeconds;
    bool expiresInAboutAMinute = secondsLeft is > 30 and <= 60;
    return $"{key} = {contents.Text} (expires in about a minute: {expiresInAboutAMinute})";
}

// The app under test: asks Redis first, asks the origin on a miss, and keeps what the origin said for a minute.
sealed class ProductApp(CurlClient client, string originUrl, string redisUrl, bool shouldWriteCache)
{
    private static readonly CurlAuthenticationOptions Login = new() { UserName = "app", Password = "s3cret" };

    public async Task<string> GetProductAsync(string productId)
    {
        string key = CacheKeyFor(productId);
        string cached = await SendRedisCommandAsync($"GET/{key}");
        bool isCacheHit = cached != "";
        if (isCacheHit)
        {
            return cached;
        }

        var request = new CurlRequest(HttpMethod.Get, $"{originUrl}products/{productId}.txt") { Authentication = Login };
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string product = await new StreamReader(body).ReadToEndAsync();
        if (response.StatusCode != 200)
        {
            return "not found";
        }

        if (shouldWriteCache)
        {
            await SendRedisCommandAsync($"SET/{key}/{Uri.EscapeDataString(product)}/EX/60");
        }

        return product;
    }

    public Task WarmUpAsync() => SendRedisCommandAsync("GET/warm-up");

    public Task DeleteCachedProductAsync(string productId) => SendRedisCommandAsync($"DEL/{CacheKeyFor(productId)}");

    private static string CacheKeyFor(string productId) => $"cache:product:{productId}";

    // A Redis command is the URL path; the answer is its text and a line feed, and null is a lone line feed.
    private async Task<string> SendRedisCommandAsync(string command)
    {
        var request = new CurlRequest(HttpMethod.Get, redisUrl + command) { Authentication = Login };
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string answer = await new StreamReader(body).ReadToEndAsync();
        return answer.TrimEnd('\n');
    }
}
