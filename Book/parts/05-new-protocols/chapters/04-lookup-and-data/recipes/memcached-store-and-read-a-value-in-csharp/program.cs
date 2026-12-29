// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A Memcached server inside the test: Surl.Api seeds and checks the cache, Curl.Api plays the program under test.
// Run: dotnet run program.cs [-- case]
//   (no argument)  a value read by the client, and one the client stores
//   missing        a key that is not there
//   add-twice      add stores a key only once
//   expire         a value with a limit, then expired at once
//   login          an account whose password would cross in clear
#:package Surly.Surl.Api@0.4.0-preview.38
#:package Surly.Curl.Api@0.4.0-preview.34

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "store";
bool requiresLogin = scenario == "login";

// The server: a cache on a free port, open to everyone unless the case is about logging in.
var options = new SurlServerOptions
{
    ListenUrls = { "memcached://127.0.0.1:0" },
    AllowAnonymous = !requiresLogin,
};
if (requiresLogin)
{
    options.Accounts.Add(new SurlAccount("alice", "s3cret"));
}

await using SurlServer server = await SurlServer.StartAsync(options);
await using CurlClient client = CurlClient.Create();
SurlServerMemcachedItems cache = server.MemcachedItems;

switch (scenario)
{
    case "missing":
        await ShowStoredValueAsync("nobody");
        return await RunCommandAsync("get", "nobody");
    case "add-twice":
        await RunCommandAsync("add", "once", "first");
        int secondAdd = await RunCommandAsync("add", "once", "second");
        await ShowStoredValueAsync("once");
        return secondAdd;
    case "expire":
        await cache.SetAsync("session", "abc", TimeSpan.FromMinutes(1));
        SurlMemcachedItem session = await cache.GetAsync("session");
        Console.WriteLine($"session expires: {session.Info.ExpiresAt is not null}");
        await RunCommandAsync("touch", "session?exptime=-1");
        await ShowStoredValueAsync("session");
        return await RunCommandAsync("get", "session");
    case "login":
        await cache.SetAsync("greeting", "hello");
        return await RunCommandAsync("get", "greeting");
    default:
        await cache.SetAsync("greeting", "hello");
        await RunCommandAsync("get", "greeting");
        await RunCommandAsync("set", "visits", "9");
        await ShowStoredValueAsync("visits");
        return 0;
}

// The cache as the test sees it, read with no client and no login.
async Task ShowStoredValueAsync(string key)
{
    try
    {
        SurlMemcachedItem item = await cache.GetAsync(key);
        Console.WriteLine($"the server holds {key}: {item.Text}");
    }
    catch (SurlNotFoundException)
    {
        Console.WriteLine($"the server holds no {key}");
    }
}

// The client: the URL path is the Memcached command and its key, and the body is the value to store.
async Task<int> RunCommandAsync(string command, string keyAndQuery, string? value = null)
{
    string label = $"{command} {keyAndQuery.Split('?')[0]}";
    var request = new CurlRequest(value is null ? HttpMethod.Get : HttpMethod.Post, $"{server.BoundUrl}{command}/{keyAndQuery}")
    {
        Body = value is null ? null : CurlContent.FromBytes(Encoding.UTF8.GetBytes(value)),
        Authentication = requiresLogin ? new CurlAuthenticationOptions { UserName = "alice", Password = "s3cret" } : null,
    };
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string reply = await new StreamReader(body).ReadToEndAsync();
        Console.WriteLine($"{label}: {reply.TrimEnd('\n')}");
        return 0;
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{label}: curl error {(int)failure.Code}, {failure.Message}");
        return (int)failure.Code;
    }
}
