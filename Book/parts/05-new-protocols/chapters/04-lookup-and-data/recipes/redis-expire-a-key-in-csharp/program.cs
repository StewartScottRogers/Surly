// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Sets a Redis key with an expiry through Surl.Api, reads it with Surl.Api and Curl.Api while it lives and after it has gone.
// Run: dotnet run program.cs [-- case]
//   (no argument)    a key that lives a minute, read; then one second, read after it has gone
//   no-expiry        a key with no expiry
//   bounds           expiries Surl.Api refuses
//   no-plaintext     log in without AllowPlaintextAuthentication
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "expire";

// The server: a Redis store on a free port and one account, whose password may cross the plain listener.
var options = new SurlServerOptions
{
    ListenUrls = { "redis://127.0.0.1:0" },
    AllowPlaintextAuthentication = scenario != "no-plaintext",
};
options.Accounts.Add(new SurlAccount("alice", "s3cret"));
await using SurlServer server = await SurlServer.StartAsync(options);

// The seed: a string key set as a SET would, with no client and no login. The expiry is a TimeSpan.
if (scenario == "bounds")
{
    await TryExpiriesOutOfBoundsAsync();
    return 0;
}

// A minute is far longer than the reads take, even on a slow machine.
TimeSpan? firstExpiry = scenario == "no-expiry" ? null : TimeSpan.FromMinutes(1);
await server.Keys.SetAsync("session", "abc", firstExpiry);
if (scenario == "no-plaintext")
{
    return await GetThroughClientAsync();
}

await ReadWithoutClientAsync("before");
await GetThroughClientAsync();
if (scenario == "no-expiry")
{
    return 0;
}

// Set it again with an expiry of one second, then wait two: a slow machine only waits longer.
await server.Keys.SetAsync("session", "abc", TimeSpan.FromSeconds(1));
await Task.Delay(2000);
await ReadWithoutClientAsync("after");
await GetThroughClientAsync();
return 0;

async Task TryExpiriesOutOfBoundsAsync()
{
    TimeSpan[] refusedExpiries = [TimeSpan.Zero, TimeSpan.FromDays(366)];
    foreach (TimeSpan expiry in refusedExpiries)
    {
        try
        {
            await server.Keys.SetAsync("session", "abc", expiry);
        }
        catch (ArgumentOutOfRangeException)
        {
            Console.WriteLine($"expiry {expiry}: refused");
        }
    }

    await server.Keys.SetAsync("session", "abc", TimeSpan.FromMilliseconds(1));
    Console.WriteLine("expiry 1 millisecond: accepted");
}

// The store as the test sees it, read without a client: the value and when it expires.
async Task ReadWithoutClientAsync(string when)
{
    try
    {
        SurlKeyContents key = await server.Keys.GetAsync("session");
        Console.WriteLine($"{when}: {key.Info.Type} \"{key.Text}\", expires {DescribeExpiry(key.Info)}");
    }
    catch (SurlNotFoundException)
    {
        Console.WriteLine($"{when}: no such key");
    }
}

static string DescribeExpiry(SurlKeyInfo info)
{
    if (info.ExpiresAt is not { } expiresAt)
    {
        return "never";
    }

    bool isInTheFuture = expiresAt > DateTimeOffset.UtcNow;
    return isInTheFuture ? "in the future" : "in the past";
}

// The client: Redis over the URL path, GET session, logged in as alice; null is an empty body.
async Task<int> GetThroughClientAsync()
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}GET/session")
    {
        Authentication = new CurlAuthenticationOptions { UserName = "alice", Password = "s3cret" },
    };
    await using CurlClient client = CurlClient.Create();
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string answer = await new StreamReader(body).ReadToEndAsync();
        Console.WriteLine($"curl: {answer.Length} characters, \"{answer.TrimEnd('\n')}\"");
        return 0;
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"curl error {(int)failure.Code}: {failure.Message}");
        return (int)failure.Code;
    }
}
