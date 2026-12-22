// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Tests share one in-process Surl.Api server. Each test adds an account of its own before it runs
// and removes it, and the files it made, after; the account cannot outlive the test.
// Run: dotnet run account-per-test.cs [-- <case>]
//   (no argument)  two tests in turn, each with its own account, cleaned up after
//   overlap        two tests' accounts at once: what one can read of the other's files
//   imap           a test account over IMAP
//   leftover       a test that never removed its account, and the next run that adds it again
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Authentication;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "in-turn";

// One server for every test: HTTP and IMAP, uploads on, and a standing account of the fixture's own,
// so the server needs a login however many test accounts come and go.
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0", "imap://127.0.0.1:0" },
    AllowUploads = true,
    RecordExchanges = true,
};
options.Accounts.Add(new SurlAccount("fixture", "fixture-secret"));
await using SurlServer server = await SurlServer.StartAsync(options);
string httpUrl = $"{server.BoundUrls[0]}";
string imapUrl = $"{server.BoundUrls[1]}";
await using CurlClient client = CurlClient.Create();

switch (scenario)
{
    case "overlap":
        await ShowTwoAccountsAtOnceAsync();
        return 1;
    case "imap":
        await ShowAnAccountOverImapAsync();
        return 1;
    case "leftover":
        ShowALeftoverAccount();
        return 1;
}

await RunTwoTestsInTurnAsync();
await ShowWhatIsLeftAfterwardsAsync();
return 0;

// Two tests in turn, each wrapped the same way: an account before, the account and its files gone after.
async Task RunTwoTestsInTurnAsync()
{
    foreach (string testAccount in new[] { "test-1", "test-2" })
    {
        server.Accounts.Add(testAccount, $"{testAccount}-secret");
        try
        {
            string uploadStatus = await SendAsync(Put(testAccount, $"{testAccount}.txt"));
            string readBackStatus = await SendAsync(Get(testAccount, $"{testAccount}.txt"));
            Console.WriteLine($"{testAccount}: upload {uploadStatus}, read back {readBackStatus}");
        }
        finally
        {
            await server.Files.DeleteAsync($"/{testAccount}.txt");
            server.Accounts.Remove(testAccount);
        }
    }
}

async Task ShowWhatIsLeftAfterwardsAsync()
{
    Console.WriteLine($"test-1 logs in afterwards: {await SendAsync(Get("test-1", "test-1.txt"))}");

    SurlFolderPage rootListing = await server.Files.ListAsync("/");
    Console.WriteLine($"files left: {rootListing.Entries.Count}");

    IEnumerable<string> accountChanges = server
        .FindEvents(new SurlEventQuery { Store = StoreKind.Accounts })
        .Cast<StoreChangedEvent>()
        .Select(change => $"{change.Change} {change.Name}");
    Console.WriteLine($"accounts store: {string.Join(", ", accountChanges)}");
}

async Task ShowTwoAccountsAtOnceAsync()
{
    server.Accounts.Add("test-1", "test-1-secret");
    server.Accounts.Add("test-2", "test-2-secret");
    await SendAsync(Put("test-1", "test-1.txt"));
    Console.WriteLine($"test-2 reads test-1.txt: {await SendAsync(Get("test-2", "test-1.txt"))}");
}

async Task ShowAnAccountOverImapAsync()
{
    server.Accounts.Add("test-1", "test-1-secret");
    Console.WriteLine($"test-1 lists its IMAP mailboxes: {await ImapAsync("test-1", "", client)}");
    Console.WriteLine($"test-1 reads its INBOX: {await ImapAsync("test-1", "INBOX?ALL", client)}");
    server.Accounts.Remove("test-1");

    // The client's connection is still logged in as test-1 and keeps its login; a new one logs in afresh.
    Console.WriteLine($"test-1 on its open connection after Remove: {await ImapAsync("test-1", "", client)}");
    await using CurlClient freshClient = CurlClient.Create();
    Console.WriteLine($"test-1 logs in afresh after Remove: {await ImapAsync("test-1", "", freshClient)}");
}

void ShowALeftoverAccount()
{
    server.Accounts.Add("test-1", "test-1-secret");
    // ... the test crashes here, and nothing removes the account ...
    try
    {
        server.Accounts.Add("test-1", "test-1-secret");
    }
    catch (Exception refused)
    {
        Console.WriteLine($"adding test-1 again: {refused.GetType().Name}: {refused.Message}");
    }
}

// Requests as a test makes them, logged in as its own account with Digest.
CurlRequest Put(string account, string path)
{
    return new CurlRequest(HttpMethod.Put, $"{httpUrl}{path}")
    {
        Authentication = DigestLogin(account),
        Body = "test result\n"u8.ToArray(),
    };
}

CurlRequest Get(string account, string path)
{
    return new CurlRequest(HttpMethod.Get, $"{httpUrl}{path}") { Authentication = DigestLogin(account) };
}

static CurlAuthenticationOptions DigestLogin(string account)
{
    return new CurlAuthenticationOptions
    {
        UserName = account,
        Password = $"{account}-secret",
        HttpAuthentication = HttpAuthenticationMethods.Digest,
    };
}

async Task<string> SendAsync(CurlRequest request)
{
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    await body.CopyToAsync(Stream.Null);
    return $"{response.StatusCode}";
}

// An IMAP request: "ok", or the CurlException code it threw.
async Task<string> ImapAsync(string account, string path, CurlClient imapClient)
{
    var request = new CurlRequest(HttpMethod.Get, $"{imapUrl}{path}")
    {
        Authentication = new CurlAuthenticationOptions { UserName = account, Password = $"{account}-secret" },
    };
    try
    {
        CurlResponse response = await imapClient.SendAsync(request, CancellationToken.None);
        await response.Body.DisposeAsync();
        return "ok";
    }
    catch (CurlException failed)
    {
        return $"CurlException {failed.Code}: {failed.Message}";
    }
}
