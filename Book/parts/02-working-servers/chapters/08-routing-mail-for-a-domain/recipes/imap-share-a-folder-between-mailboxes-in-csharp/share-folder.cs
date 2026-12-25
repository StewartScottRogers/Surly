// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of shared folders: an in-process Surl server shares team with Ann and Bob, and ops with
// the group oncall, Bob and Carol. The client lists each member's shared folders with Curl.Api,
// Ann appends to team, and Bob reads what she put there.
// Run: dotnet run share-folder.cs [-- <case>]
//   (no argument)  the test: list each member's shared folders, append as Ann, read as Bob
//   namespace      where the server says shared folders live
//   non-member     Carol tries to read team
//   store          the folders each owner has, as the server's store lists them
//   typo           a member's address misspelt in the options
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "test";
bool shouldMisspellBob = scenario == "typo";

SurlServerOptions options = BuildServerOptions(shouldMisspellBob);
SurlServer server;
try
{
    server = await SurlServer.StartAsync(options);
}
catch (SurlServerStartException refused)
{
    Console.WriteLine($"not started: {refused.ExitCode}: {refused.Lines[0]}");
    return 2;
}

await using var _ = server;
await using CurlClient client = CurlClient.Create();
string imapUrl = $"{server.BoundUrl}";

switch (scenario)
{
    case "namespace":
        Console.WriteLine(await ReadFirstLineAsync("ann", "", imapCommand: "NAMESPACE"));
        return 0;
    case "non-member":
        Console.WriteLine($"carol reads team: {await ReadFirstLineAsync("carol", "Shared/team;UID=1")}");
        return 1;
    case "store":
        await PrintStoredFoldersAsync(server);
        return 0;
}

// The client's view: each member's LIST, keeping the folders under Shared/ that can be selected.
(string Member, string ExpectedFolders)[] expectedSharing =
[
    ("ann", "Shared/team"),
    ("bob", "Shared/ops, Shared/team"),
    ("carol", "Shared/ops"),
];
bool doesEveryListMatch = true;
foreach ((string member, string expectedFolders) in expectedSharing)
{
    string sharedFolders = string.Join(", ", await ListSharedFoldersAsync(member));
    Console.WriteLine($"{member} shares: {sharedFolders}");
    doesEveryListMatch &= sharedFolders == expectedFolders;
}

// Ann appends the rota to team: a PUT with a body of known length is an IMAP APPEND.
byte[] rota = "From: ann@example.com\r\nTo: team@example.com\r\nSubject: On-call rota for December\r\n\r\nBob takes the first week.\r\n"u8.ToArray();
await AppendAsync("ann", "Shared/team", rota);

// Bob reads it back.
string subject = await ReadFirstLineAsync("bob", "Shared/team;UID=1;SECTION=HEADER.FIELDS%20(SUBJECT)");
Console.WriteLine($"bob reads team: {subject}");
bool didBobReadTheRota = subject == "Subject: On-call rota for December";
bool hasTestPassed = doesEveryListMatch && didBobReadTheRota;
return hasTestPassed ? 0 : 1;

// The shared folders a member's LIST names: the lines for Shared/..., less the \Noselect parent.
async Task<List<string>> ListSharedFoldersAsync(string member)
{
    var listRequest = new CurlRequest(HttpMethod.Get, imapUrl)
    {
        Authentication = LoginOf(member),
    };
    string listing = await SendAsync(listRequest);
    return listing
        .Split("\r\n")
        .Where(line => line.StartsWith("* LIST "))
        .Where(line => !line.Contains(@"\Noselect"))
        .Select(line => line[(line.LastIndexOf(' ') + 1)..])
        .Where(folderName => folderName.StartsWith("Shared/"))
        .ToList();
}

// A GET (a LIST for an empty path), or an IMAP command of its own; answers the body's first line, or the error.
async Task<string> ReadFirstLineAsync(string member, string path, string? imapCommand = null)
{
    var request = new CurlRequest(HttpMethod.Get, imapUrl + path)
    {
        Authentication = LoginOf(member),
        CustomRequest = imapCommand,
    };
    string answer = await SendAsync(request);
    return answer.Split("\r\n")[0];
}

async Task AppendAsync(string member, string path, byte[] message)
{
    var appendRequest = new CurlRequest(HttpMethod.Put, imapUrl + path)
    {
        Authentication = LoginOf(member),
        Body = CurlContent.FromStream(new MemoryStream(message), message.Length),
    };
    await SendAsync(appendRequest);
}

static CurlAuthenticationOptions LoginOf(string member)
{
    return new CurlAuthenticationOptions { UserName = $"{member}@example.com", Password = $"{member}pass" };
}

// One Curl.Api request; answers the whole body, or the error.
async Task<string> SendAsync(CurlRequest request)
{
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        return await new StreamReader(body, Encoding.ASCII).ReadToEndAsync();
    }
    catch (CurlException failure)
    {
        return $"curl error {(int)failure.Code}, {failure.Code}: {failure.Message}";
    }
}

// IMAP on a free port for example.com: three mailboxes, a group, and two shared folders.
static SurlServerOptions BuildServerOptions(bool shouldMisspellBob)
{
    var options = new SurlServerOptions { ListenUrls = { "imap://127.0.0.1:0" } };
    options.MailDomains.Add("example.com");
    foreach (string owner in new[] { "ann", "bob", "carol" })
    {
        options.Mailboxes.Add($"{owner}@example.com:{owner}pass");
    }

    string teamFolder = shouldMisspellBob
        ? "team=ann@example.com,bobb@example.com"
        : "team=ann@example.com,bob@example.com";
    options.Groups.Add("oncall=bob@example.com,carol@example.com");
    options.SharedFolders.Add(teamFolder);
    options.SharedFolders.Add("ops=@oncall");
    return options;
}

static async Task PrintStoredFoldersAsync(SurlServer server)
{
    foreach (string owner in new[] { "ann@example.com", "bob@example.com", "carol@example.com" })
    {
        IReadOnlyList<SurlMailboxInfo> folders = await server.Mail.ListMailboxesAsync(owner);
        IEnumerable<string> folderNames = folders.Select(folder => folder.Name);
        Console.WriteLine($"{owner}: {string.Join(", ", folderNames)}");
    }
}
