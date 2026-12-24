// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of a session that expires, with Surl.Api and Curl.Api in one process: the test seeds a short-lived
// session in the Redis store, asks the app, and asks again until the app says the user is logged out.
// Run: dotnet run program.cs -- <scenario>
//   solution   a session that lives six seconds, the app before and after, and the store afterwards
//   lifetimes  a session with a minute to live, one with no expiry, and one never seeded
//   strict     a server without AllowPlaintextAuthentication
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "solution";
bool isStrict = scenario == "strict";

// One server: a Redis store for the sessions and an HTTP listener for the app's pages, one account for both.
// AllowPlaintextAuthentication is --allow-plaintext-auth: both listeners are plain.
var options = new SurlServerOptions
{
    ListenUrls = { "redis://127.0.0.1:0", "http://127.0.0.1:0" },
    AllowPlaintextAuthentication = !isStrict,
};
options.Accounts.Add(new SurlAccount("app", "s3cret"));
options.Files["account.txt"] = "your orders and settings\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
string redisUrl = server.BoundUrls[0].ToString();
string httpUrl = server.BoundUrls[1].ToString();
await using CurlClient client = CurlClient.Create(new CurlClientOptions { Timeout = TimeSpan.FromSeconds(10) });
var appLogin = new CurlAuthenticationOptions { UserName = "app", Password = "s3cret" };

if (isStrict)
{
    Console.WriteLine($"app: {await AskTheAppOrDescribeRefusalAsync("abc")}");
    return 0;
}

// A first Curl.Api request sets the engine up, which takes seconds; make it before the clock starts.
await AskTheAppAsync("warm-up");

if (scenario == "solution")
{
    await TestTheSessionExpiresAsync();
    return 0;
}

await TestTheSessionLifetimesAsync();
return 0;

async Task TestTheSessionExpiresAsync()
{
    await server.Keys.SetAsync("session:abc", "alice", TimeSpan.FromSeconds(6));
    Console.WriteLine($"at once: {await AskTheAppAsync("abc")}");
    string laterAnswer = await AskUntilLoggedOutAsync("abc");
    Console.WriteLine($"later: {laterAnswer}");
    Console.WriteLine($"store: {await DescribeStoredKeyAsync("session:abc")}");
}

async Task TestTheSessionLifetimesAsync()
{
    await server.Keys.SetAsync("session:def", "bob", TimeSpan.FromSeconds(60));
    Console.WriteLine($"with EX 60: {await DescribeStoredKeyAsync("session:def")}");
    await server.Keys.SetAsync("session:ghi", "carol", null);
    Console.WriteLine($"with no expiry: {await DescribeStoredKeyAsync("session:ghi")}");
    Console.WriteLine($"never seeded: {await AskTheAppAsync("nobody")}");
}

// Ask again once a second, at most fifteen times, until the app says logged out.
async Task<string> AskUntilLoggedOutAsync(string session)
{
    string answer = "";
    for (int attempt = 0; attempt < 15 && !IsLoggedOut(answer); attempt++)
    {
        await Task.Delay(TimeSpan.FromSeconds(1));
        answer = await AskTheAppAsync(session);
    }

    return answer;
}

static bool IsLoggedOut(string answer)
{
    return answer.StartsWith("logged out", StringComparison.Ordinal);
}

async Task<string> AskTheAppOrDescribeRefusalAsync(string session)
{
    try
    {
        return await AskTheAppAsync(session);
    }
    catch (CurlException refused)
    {
        return $"CurlException {(int)refused.Code} {refused.Code}: {refused.Message}";
    }
}

// The app: looks the session up with a GET over Redis; the body is the value and a line feed, and a lone line feed
// for a missing or expired key. With a user, it shows the account page it fetches over HTTP.
async Task<string> AskTheAppAsync(string session)
{
    string sessionLookup = await FetchAsync($"{redisUrl}GET/session:{session}");
    string user = sessionLookup.TrimEnd('\n');
    if (user.Length == 0)
    {
        return "logged out: sign in again";
    }

    string accountPage = await FetchAsync($"{httpUrl}account.txt");
    return $"logged in as {user}: {accountPage.TrimEnd('\n')}";
}

async Task<string> FetchAsync(string url)
{
    var request = new CurlRequest(HttpMethod.Get, url) { Authentication = appLogin };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    return await new StreamReader(body).ReadToEndAsync();
}

// The store, read from the server's side: the key's value and how long it has left, or that it is gone.
async Task<string> DescribeStoredKeyAsync(string key)
{
    SurlKeyContents contents;
    try
    {
        contents = await server.Keys.GetAsync(key);
    }
    catch (SurlNotFoundException)
    {
        return "no such key";
    }

    TimeSpan? timeLeft = contents.Info.ExpiresAt - DateTimeOffset.UtcNow;
    return $"{contents.Text}, {DescribeTimeLeft(timeLeft)}";
}

static string DescribeTimeLeft(TimeSpan? timeLeft)
{
    if (timeLeft is null)
    {
        return "no expiry";
    }

    if (timeLeft is { TotalSeconds: > 0 and <= 60 })
    {
        return "expires within 60 s";
    }

    return $"expires in {timeLeft}";
}
