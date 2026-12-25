// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Uploads three files at once with Curl.Api, then lists the folder with Files.ListAsync.
// Run: dotnet run program.cs [-- <case>]
//   (none)          three PUTs to /reports/ at once, logged in (the default)
//   one-at-a-time   the same three, each awaited before the next
//   no-login        the same three at once with no login
//   missing-folder  the same three at once into /nowhere/
//   read-only       the same three at once to a server with uploads off
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Options.Authentication;
using Surl.Api;

string caseName = args.Length > 0 ? args[0] : "at-once";
bool isReadOnly = caseName == "read-only";
bool shouldLogIn = caseName != "no-login";
bool shouldUploadOneAtATime = caseName == "one-at-a-time";

// The server: one account, uploads on (unless read-only), and a report already in /reports.
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    Accounts = { new SurlAccount("alice", "s3cret") },
    AllowUploads = !isReadOnly,
    RecordExchanges = true,
};
options.Files["reports/old.txt"] = "from last week\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);

// The batch: name and bytes, as a tool would have them.
(string Name, string Text)[] batch = [("a.txt", "alpha\n"), ("b.txt", "bravo\n"), ("c.txt", "charlie\n")];
string folder = caseName == "missing-folder" ? "nowhere/" : "reports/";
var login = new CurlAuthenticationOptions
{
    UserName = "alice",
    Password = "s3cret",
    HttpAuthentication = HttpAuthenticationMethods.Digest,
};

// One client shared by every request; each PUT is its own task.
await using CurlClient client = CurlClient.Create();
UploadAnswer[] answers = shouldUploadOneAtATime
    ? await PutOneAtATimeAsync()
    : await Task.WhenAll(batch.Select(PutAsync));

foreach (UploadAnswer answer in answers)
{
    Console.WriteLine(answer.Describe());
}

Console.WriteLine($"connections: {server.Exchanges.Count}");

// What the server holds: every name in /reports, read from its store, not over the wire.
SurlFolderPage listing = await server.Files.ListAsync("/reports");
IEnumerable<string> storedNames = listing.Entries.Select(entry => entry.Name);
Console.WriteLine($"/reports holds: {string.Join(", ", storedNames)}");

// Like curl -f over the batch: 22 if any file was refused, 0 if every one arrived.
bool didEveryFileArrive = answers.All(answer => answer.WasStored);
return didEveryFileArrive ? 0 : 22;

async Task<UploadAnswer> PutAsync((string Name, string Text) file)
{
    string path = $"/{folder}{file.Name}";
    var request = new CurlRequest(HttpMethod.Put, $"{server.BoundUrl}{folder}{file.Name}")
    {
        Authentication = shouldLogIn ? login : null,
        Body = Encoding.UTF8.GetBytes(file.Text),
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await response.Body.DisposeAsync();
    return new UploadAnswer(path, response.StatusCode, response.ReasonPhrase);
}

async Task<UploadAnswer[]> PutOneAtATimeAsync()
{
    var answersInOrder = new List<UploadAnswer>();
    foreach ((string Name, string Text) file in batch)
    {
        answersInOrder.Add(await PutAsync(file));
    }

    return [.. answersInOrder];
}

// One PUT's answer: 201 Created and 204 No Content are the two that mean the file arrived.
sealed record UploadAnswer(string Path, int StatusCode, string? ReasonPhrase)
{
    public bool WasStored => StatusCode is 201 or 204;

    public string Describe() => $"PUT {Path}: {StatusCode} {ReasonPhrase}";
}
