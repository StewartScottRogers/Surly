// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of a shared team folder: an in-process Surl server shares Shared/team between ann and bob;
// ann appends a notice, both read it with Curl.Api, bob flags it, and ann sees the flag.
// Run: dotnet run team-folder.cs [-- <case>]
//   (no argument)  the test: append as ann, read as both, flag as bob, search as ann
//   non-member     carol, who is not a member, tries to read the folder
//   deliver        the test seeds mail for team@example.com through Surl.Api
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "test";

// IMAP over a mail store for example.com; ann and bob share the folder team.
var options = new SurlServerOptions { ListenUrls = { "imap://127.0.0.1:0" } };
options.MailDomains.Add("example.com");
foreach (string member in new[] { "ann", "bob", "carol" })
{
    options.Mailboxes.Add($"{member}@example.com:{member}pass");
}
options.SharedFolders.Add("team=ann@example.com,bob@example.com");
await using SurlServer server = await SurlServer.StartAsync(options);
Uri imapUrl = server.BoundUrls[0];
byte[] notice = "From: app@example.com\r\nTo: team@example.com\r\nSubject: Server maintenance tonight\r\n\r\nThe build server is down from 22:00.\r\n"u8.ToArray();
await using CurlClient client = CurlClient.Create();

if (scenario == "deliver")
{
    await TryDeliveringToTheTeamAddressAsync();
    return 1;
}

// Ann puts the notice in the folder: a PUT with a body of known length is an IMAP APPEND, which answers no body.
string appendAnswer = await FetchAsync("ann", "Shared/team", notice);
string appendOutcome = appendAnswer == "" ? "done" : appendAnswer;
Console.WriteLine($"ann appends: {appendOutcome}");

if (scenario == "non-member")
{
    await ShowCarolIsKeptOutAsync();
    return 1;
}

// Both members read it with Curl.Api.
foreach (string member in new[] { "bob", "ann" })
{
    string subjectLine = await FetchAsync(member, "Shared/team;UID=1;SECTION=HEADER.FIELDS%20(SUBJECT)");
    Console.WriteLine($"{member} reads: {subjectLine}");
}

// Bob flags it: CustomRequest sends the IMAP command STORE unchanged, on message number 1.
string storeAnswer = await FetchAsync("bob", "Shared/team", command: @"STORE 1 +FLAGS (\Flagged)");
Console.WriteLine($"bob flags: {storeAnswer}");

// Ann sees the flag, by search and in the store.
string searchResult = await FetchAsync("ann", "Shared/team?FLAGGED");
Console.WriteLine($"ann searches: {searchResult}");
SurlMessagePage listed = await server.Mail.ListMessagesAsync("ann@example.com", "Shared/team");
SurlMessageSummary teamNotice = listed.Messages[0];
Console.WriteLine($"store: UID {teamNotice.Uid} {string.Join(" ", teamNotice.Flags)}");

bool didAnnFindTheFlaggedNotice = searchResult == "* SEARCH 1";
return didAnnFindTheFlaggedNotice ? 0 : 1;

// The folder has no address, so the store will not deliver to one.
async Task TryDeliveringToTheTeamAddressAsync()
{
    try
    {
        await server.Mail.DeliverAsync("team@example.com", notice);
    }
    catch (SurlSeedRefusedException refused)
    {
        Console.WriteLine($"not delivered: {refused.Message}");
    }
}

async Task ShowCarolIsKeptOutAsync()
{
    string carolRead = await FetchAsync("carol", "Shared/team;UID=1");
    Console.WriteLine($"carol reads: {carolRead}");

    foreach (string owner in new[] { "ann@example.com", "carol@example.com" })
    {
        IEnumerable<string> mailboxNames = (await server.Mail.ListMailboxesAsync(owner))
            .Select(mailbox => mailbox.Name);
        Console.WriteLine($"{owner} has: {string.Join(", ", mailboxNames)}");
    }
}

// One Curl.Api request as a member: a GET, with a body a PUT, with a command a custom IMAP command.
// Answers the body's first line, or the error.
async Task<string> FetchAsync(string member, string path, byte[]? body = null, string? command = null)
{
    bool isUpload = body is not null;
    HttpMethod method = isUpload ? HttpMethod.Put : HttpMethod.Get;
    var request = new CurlRequest(method, $"{imapUrl}{path}")
    {
        Authentication = new CurlAuthenticationOptions { UserName = $"{member}@example.com", Password = $"{member}pass" },
        CustomRequest = command,
        Body = body is null ? null : CurlContent.FromStream(new MemoryStream(body), body.Length),
    };

    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream responseBody = response.Body;
        string text = await new StreamReader(responseBody).ReadToEndAsync();
        return text.Split("\r\n")[0];
    }
    catch (CurlException failure)
    {
        return $"curl error {(int)failure.Code}: {failure.Message}";
    }
}
