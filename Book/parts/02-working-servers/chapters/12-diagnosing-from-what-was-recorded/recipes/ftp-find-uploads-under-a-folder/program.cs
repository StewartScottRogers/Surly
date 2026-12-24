// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test finds every upload under /uploads in the server's record, and not the one in /uploads2,
// with SurlEventQuery.Name. The server and the client are both in this process.
// Run: dotnet run program.cs [-- <case>]
//   (none)    the uploads under /uploads (the default)
//   all       the same query with no Name
//   nested    a Name that is a subfolder
//   case      a Name in the wrong case
//   detail    what one upload's event holds
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;
using Curl.Api.Options.Protocols;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "under";

var options = new SurlServerOptions
{
    ListenUrls = { "ftp://127.0.0.1:0" },
    AllowAnonymous = true,
    AllowUploads = true,
    RecordExchanges = true,
};
await using SurlServer server = await SurlServer.StartAsync(options);
await using CurlClient client = CurlClient.Create();

// The code under test uploads four files: three under /uploads, one in the folder /uploads2.
await UploadAsync("uploads/a.txt", "alpha\n");
await UploadAsync("uploads/b.txt", "beta\n");
await UploadAsync("uploads/2026/c.txt", "gamma\n");
await UploadAsync("uploads2/d.txt", "delta\n");

// The last upload's event is kept after the earlier ones: wait, bounded, for it, and the rest are there.
var lastUpload = new SurlEventQuery { Store = StoreKind.Content, Name = "/uploads2/d.txt" };
await server.WaitForEventAsync(lastUpload, TimeSpan.FromSeconds(30));

if (scenario == "detail")
{
    PrintFirstUpload();
    return 0;
}

string folderName = scenario switch
{
    "all" => "",
    "nested" => "/uploads/2026",
    "case" => "/Uploads",
    _ => "/uploads",
};
PrintChangesUnder(folderName);
return 0;

async Task UploadAsync(string path, string text)
{
    var put = new CurlRequest(HttpMethod.Put, $"ftp://127.0.0.1:{server.BoundUrl.Port}/{path}")
    {
        Body = System.Text.Encoding.UTF8.GetBytes(text),
        Ftp = new CurlFtpOptions { CreateMissingDirectories = FtpCreateMissingDirectories.Create },
    };
    CurlResponse response = await client.SendAsync(put, CancellationToken.None);
    await using Stream body = response.Body;
    await body.CopyToAsync(Stream.Null);
}

void PrintFirstUpload()
{
    var firstUploadQuery = new SurlEventQuery { Store = StoreKind.Content, Name = "/uploads/a.txt" };
    var firstUpload = (StoreChangedEvent)server.FindEvents(firstUploadQuery).Single();
    bool isExchangeRecorded = firstUpload.ExchangeId is not null;
    Console.WriteLine($"{firstUpload.Change} {firstUpload.Name}, {firstUpload.ByteCount} bytes, exchange recorded: {isExchangeRecorded}");
}

// A new folder is a change too: Created for the folder, Written for each file stored. The uploads are the writes.
void PrintChangesUnder(string folderName)
{
    bool hasFolderName = folderName != "";
    var query = new SurlEventQuery { Store = StoreKind.Content, Name = hasFolderName ? folderName : null };
    List<StoreChangedEvent> changes = server.FindEvents(query)
        .Cast<StoreChangedEvent>()
        .ToList();
    List<StoreChangedEvent> uploads = changes
        .Where(change => change.Change == StoreChangeName.Written)
        .ToList();

    string shownName = hasFolderName ? folderName : "(none)";
    Console.WriteLine($"name {shownName}: {changes.Count} events, {uploads.Count} written");
    foreach (StoreChangedEvent upload in uploads)
    {
        Console.WriteLine($"  {upload.Name} {upload.ByteCount} bytes");
    }
}
