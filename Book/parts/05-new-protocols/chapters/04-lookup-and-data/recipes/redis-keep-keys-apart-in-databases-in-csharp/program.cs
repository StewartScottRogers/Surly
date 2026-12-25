// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Seeds one Redis key name into two databases through Surl.Api and reads each back through Surl.Api and Curl.Api.
// Run: dotnet run program.cs [-- case]
//   (no argument)    greeting in databases 1 and 2, read from both, and from database 0
//   delete           DEL in one database leaves the other
//   list             the keys of each database, and DBSIZE
//   range            database 16
//   no-login         a client with no login
//   no-plaintext     log in without AllowPlaintextAuthentication
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "apart";

// The server: a Redis store on a free port and one account, whose password may cross the plain listener.
var options = new SurlServerOptions
{
    ListenUrls = { "redis://127.0.0.1:0" },
    AllowPlaintextAuthentication = scenario != "no-plaintext",
};
options.Accounts.Add(new SurlAccount("alice", "s3cret"));
await using SurlServer server = await SurlServer.StartAsync(options);

// The client, shared by every read: it logs in as alice unless the case says otherwise.
await using CurlClient client = CurlClient.Create();

if (scenario is "no-login" or "no-plaintext")
{
    bool shouldLogIn = scenario != "no-login";
    return await ReadExpectingRefusalAsync(shouldLogIn);
}

if (scenario == "range")
{
    return await TryDatabaseOutOfRangeAsync();
}

// The seed: the same key name in two databases, each with its own value, with no client and no login.
await server.Keys.SetAsync("greeting", "from-app-one", null, 1);
await server.Keys.SetAsync("greeting", "from-app-two", null, 2);

switch (scenario)
{
    case "delete":
        // DEL runs in database 1 only, and answers how many keys it removed.
        string removedCount = await RunCommandAsync("1/DEL/greeting");
        Console.WriteLine($"curl DEL in database 1: {removedCount}");
        await ShowDatabaseAsync(1);
        await ShowDatabaseAsync(2);
        break;
    case "list":
        await server.Keys.SetAsync("other", "x", null, 1);
        int[] listedDatabases = [0, 1, 2];
        foreach (int database in listedDatabases)
        {
            await ListDatabaseAsync(database);
        }

        break;
    default:
        await ShowDatabaseAsync(1);
        await ShowDatabaseAsync(2);
        await ShowDatabaseAsync(0);
        break;
}

return 0;

// One database's keys read without a client, and its size counted through the client.
async Task ListDatabaseAsync(int database)
{
    SurlKeyPage page = await server.Keys.ListAsync("*", null, 100, database);
    IEnumerable<string> keyNames = page.Keys.Select(key => key.Key);
    string keyList = string.Join(", ", keyNames);
    string databaseSize = await RunCommandAsync($"{database}/DBSIZE");
    Console.WriteLine($"database {database}: [{keyList}], DBSIZE {databaseSize}");
}

// One database as the test sees it: read without a client, then through the client over the URL.
async Task ShowDatabaseAsync(int database)
{
    string seenByServer = await ReadWithoutClientAsync(database);

    // The database number is the first segment of the URL path, then the command and its arguments.
    string seenByClient = await RunCommandAsync($"{database}/GET/greeting");
    string clientReply = seenByClient == "" ? "null" : $"\"{seenByClient}\"";
    Console.WriteLine($"database {database}: server {seenByServer}, curl {clientReply}");
}

async Task<string> ReadWithoutClientAsync(int database)
{
    try
    {
        SurlKeyContents greeting = await server.Keys.GetAsync("greeting", database);
        return $"\"{greeting.Text}\"";
    }
    catch (SurlNotFoundException)
    {
        return "no such key";
    }
}

// Redis over the URL path, as alice; the body is the answer plus a line feed, and null is a lone line feed.
async Task<string> RunCommandAsync(string commandPath, bool shouldLogIn = true)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{commandPath}")
    {
        Authentication = shouldLogIn ? new CurlAuthenticationOptions { UserName = "alice", Password = "s3cret" } : null,
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string answer = await new StreamReader(body).ReadToEndAsync();
    return answer.TrimEnd('\n');
}

// Only databases 0 to 15 exist, and each of the three ways in says so its own way.
async Task<int> TryDatabaseOutOfRangeAsync()
{
    try
    {
        await server.Keys.SetAsync("greeting", "x", null, 16);
    }
    catch (ArgumentOutOfRangeException)
    {
        Console.WriteLine("Keys.SetAsync in database 16: refused");
    }

    try
    {
        await server.Keys.GetAsync("greeting", 16);
    }
    catch (SurlReadRefusedException)
    {
        Console.WriteLine("Keys.GetAsync in database 16: refused");
    }

    try
    {
        await RunCommandAsync("16/GET/greeting");
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"curl in database 16: error {(int)failure.Code}, message names {NamedReason(failure.Message)}");
        return 0;
    }

    return 1;
}

// The message's wording around the reason varies, so only the reason itself is printed when it is there.
static string NamedReason(string message)
{
    const string OutOfRange = "DB index is out of range";
    bool namesOutOfRange = message.Contains(OutOfRange);
    return namesOutOfRange ? OutOfRange : message;
}

// A login the server refuses is a CurlException, whose Code is the exit code curl would give.
async Task<int> ReadExpectingRefusalAsync(bool shouldLogIn)
{
    try
    {
        await RunCommandAsync("1/GET/greeting", shouldLogIn);
        return 0;
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"curl error {(int)failure.Code}: {failure.Message}");
        return (int)failure.Code;
    }
}
