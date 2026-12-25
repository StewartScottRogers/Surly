// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of a folder sync to an S3 bucket: Surl.Api serves the bucket in process, Curl.Api puts the files of a
// folder, lists the bucket, and after one file changes puts only that one, which the listing then proves.
// server.pem and server.key are in the folder.
// Run: dotnet run program.cs [-- <case>]
//   sync (default)      sync the folder, list the bucket, compare the store with the folder
//   one-put-per-file    count the objects the server stored for the sync
//   listing-with-sizes  the signed listing's size and ETag of each key
//   resync-one-file     change one file and sync again
//   one-more-put        count the objects stored after the second sync
//   listing-proves-it   the listing before and after the second sync
//   changed-file-reads-back   get the changed object
//   nothing-changed     sync twice with no change between
//   wrong-secret        a put signed with the wrong secret
//   uploads-off         a put to a bucket with AllowUploads off
//   nothing-arrived     a get after that refused put
//   listing-off         a listing of a bucket with ListDirectories off
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Http;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "sync";

// The folder to sync: three small reports.
Directory.CreateDirectory("site");
File.WriteAllText("site/a.csv", "region,total\nnorth,1200\n");
File.WriteAllText("site/b.csv", "region,total\nsouth,950\n");
File.WriteAllText("site/c.csv", "region,total\neast,700\n");

await using SurlServer server = await StartTheBucketAsync();

await using CurlClient client = CurlClient.Create();
var routeToTheServer = new CurlNetworkOptions { ConnectTo = [$"::127.0.0.1:{server.BoundUrl.Port}"] };
var trustTheServerCertificate = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = File.ReadAllBytes("server.pem") },
};
string secret = scenario == "wrong-secret" ? "wrong" : "s3cret";

switch (scenario)
{
    case "one-put-per-file":
        await SyncAsync();
        Console.WriteLine($"puts so far: {CountStoredPuts()}");
        break;
    case "listing-with-sizes":
        await ShowTheListingWithSizesAsync();
        break;
    case "resync-one-file" or "one-more-put":
        await ResyncAfterOneFileChangesAsync();
        break;
    case "listing-proves-it":
        await CompareTheListingBeforeAndAfterAsync();
        break;
    case "changed-file-reads-back":
        await SyncAsync();
        ChangeOneFile();
        await SyncAsync();
        Console.Write(await GetTextAsync("s3://reports/b.csv"));
        break;
    case "nothing-changed":
        await SyncTwiceWithNoChangeAsync();
        break;
    case "wrong-secret" or "uploads-off":
        Console.WriteLine($"put a.csv: {await DescribeRefusalAsync(() => PutAsync("a.csv"))}");
        break;
    case "nothing-arrived":
        Console.WriteLine($"put a.csv: {await DescribeRefusalAsync(() => PutAsync("a.csv"))}");
        Console.WriteLine($"get a.csv: {await DescribeRefusalAsync(() => GetTextAsync("s3://reports/a.csv"))}");
        break;
    case "listing-off":
        Console.WriteLine($"list: {await DescribeRefusalAsync(ListNamesAsync)}");
        break;
    default:
        await SyncAndCompareTheStoreWithTheFolderAsync();
        break;
}

return 0;

// The bucket: one key pair, and an object that was there before the sync.
async Task<SurlServer> StartTheBucketAsync()
{
    bool areUploadsOff = scenario is "uploads-off" or "nothing-arrived";
    var options = new SurlServerOptions
    {
        ListenUrls = { "s3://127.0.0.1:0" },
        CertificateFile = "server.pem",
        KeyFile = "server.key",
        Accounts = { new SurlAccount("AKIAIOSFODNN7EXAMPLE", "s3cret") },
        AllowUploads = !areUploadsOff,
        ListDirectories = scenario != "listing-off",
        RecordExchanges = true,
    };
    options.Files["reports/old.csv"] = "stale\n"u8.ToArray();
    return await SurlServer.StartAsync(options);
}

void ChangeOneFile() => File.WriteAllText("site/b.csv", "region,total\nsouth,19500\n");

IEnumerable<string> FilesToSync() => Directory.GetFiles("site").Order(StringComparer.Ordinal);

async Task SyncAndCompareTheStoreWithTheFolderAsync()
{
    Console.WriteLine($"synced: {string.Join(" ", await SyncAsync())}");
    Console.WriteLine($"listing: {await ListNamesAsync()}");
    foreach (string file in FilesToSync())
    {
        string name = Path.GetFileName(file);
        SurlFileContents stored = await server.Files.ReadAsync($"/reports/{name}");
        bool isTheSameAsTheFolder = stored.Bytes.Span.SequenceEqual(File.ReadAllBytes(file));
        Console.WriteLine($"{name} in the store matches the folder: {isTheSameAsTheFolder}");
    }
}

async Task ShowTheListingWithSizesAsync()
{
    await SyncAsync();
    foreach ((string key, ListedObject listed) in await ListSizesAndETagsAsync())
    {
        Console.WriteLine($"{key} {listed.Size} {listed.ETag}");
    }
}

async Task ResyncAfterOneFileChangesAsync()
{
    await SyncAsync();
    ChangeOneFile();
    Console.WriteLine($"changed: {string.Join(" ", await SyncAsync())}");
    if (scenario == "one-more-put")
    {
        Console.WriteLine($"puts so far: {CountStoredPuts()}");
        return;
    }

    Console.WriteLine($"listing: {await ListNamesAsync()}");
}

async Task CompareTheListingBeforeAndAfterAsync()
{
    await SyncAsync();
    Dictionary<string, ListedObject> before = await ListSizesAndETagsAsync();
    ChangeOneFile();
    await SyncAsync();
    foreach ((string key, ListedObject after) in await ListSizesAndETagsAsync())
    {
        ListedObject earlier = before[key];
        bool isUnchanged = earlier.ETag == after.ETag;
        string comparison = isUnchanged
            ? $"unchanged, {after.Size} bytes"
            : $"{earlier.Size} -> {after.Size} bytes, new ETag";
        Console.WriteLine($"{key}: {comparison}");
    }
}

async Task SyncTwiceWithNoChangeAsync()
{
    await SyncAsync();
    List<string> putAgain = await SyncAsync();
    string secondSync = putAgain.Count > 0 ? string.Join(" ", putAgain) : "nothing";
    Console.WriteLine($"second sync put: {secondSync}");
    Console.WriteLine($"puts so far: {CountStoredPuts()}");
}

// A sync: put each file of site/ whose MD5 is not the ETag of the object of that name. Returns what it put.
async Task<List<string>> SyncAsync()
{
    Dictionary<string, ListedObject> inTheBucket = await ListSizesAndETagsAsync();
    var namesPut = new List<string>();
    foreach (string file in FilesToSync())
    {
        string name = Path.GetFileName(file);
        string md5 = Convert.ToHexStringLower(MD5.HashData(File.ReadAllBytes(file)));
        bool isAlreadyThere = inTheBucket.TryGetValue(name, out ListedObject? listed) && listed.ETag == md5;
        if (isAlreadyThere)
        {
            continue;
        }

        await PutAsync(name);
        namesPut.Add(name);
    }

    return namesPut;
}

CurlAuthenticationOptions KeyPair() => new() { UserName = "AKIAIOSFODNN7EXAMPLE", Password = secret };

// A put of one file of site/ through s3://, signed from the login alone.
async Task PutAsync(string name)
{
    var request = new CurlRequest(HttpMethod.Put, $"s3://reports/{name}")
    {
        Network = routeToTheServer,
        Tls = trustTheServerCertificate,
        Authentication = KeyPair(),
        Body = CurlContent.FromBytes(File.ReadAllBytes($"site/{name}")),
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
}

// A get of a URL through the server, as text.
async Task<string> GetTextAsync(string url)
{
    var request = new CurlRequest(HttpMethod.Get, url)
    {
        Network = routeToTheServer,
        Tls = trustTheServerCertificate,
        Authentication = KeyPair(),
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    return await new StreamReader(body).ReadToEndAsync();
}

// The bucket's names, from the s3:// listing: one a line.
async Task<string> ListNamesAsync()
{
    string listing = await GetTextAsync("s3://reports/");
    string[] names = listing.Split('\n', StringSplitOptions.RemoveEmptyEntries);
    return string.Join(" ", names);
}

// The size and ETag of each key, from ListObjectsV2 signed with AWS Signature Version 4 over HTTPS to the
// bucket's host name. The signed request is HTTP/1.1.
async Task<Dictionary<string, ListedObject>> ListSizesAndETagsAsync()
{
    var request = new CurlRequest(HttpMethod.Get, "https://reports.s3.us-east-1.amazonaws.com/?list-type=2")
    {
        Network = routeToTheServer,
        Tls = trustTheServerCertificate,
        Http = new CurlHttpOptions { HttpVersion = HttpVersion.Http11 },
        Authentication = new CurlAuthenticationOptions
        {
            UserName = "AKIAIOSFODNN7EXAMPLE",
            Password = secret,
            AwsSigV4 = "aws:amz:us-east-1:s3",
        },
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string listingXml = await new StreamReader(body).ReadToEndAsync();
    return Regex.Matches(listingXml, "<Key>([^<]*)</Key>.*?<ETag>\"([^\"]*)\"</ETag><Size>(\\d+)</Size>")
        .ToDictionary(
            m => m.Groups[1].Value,
            m => new ListedObject(long.Parse(m.Groups[3].Value), m.Groups[2].Value));
}

// How many objects the server has stored for requests, as the store's own change events tell it. The object
// that was there before the sync was seeded, not put, so it has no request behind it. A put also stores the
// object's metadata, which is a change of its own.
int CountStoredPuts() => server
    .FindEvents(new SurlEventQuery { Store = StoreKind.Content })
    .OfType<StoreChangedEvent>()
    .Count(storeChange => storeChange.Change == StoreChange.Written && storeChange.ExchangeId is not null);

// What a refusal says: the exception's code and, from its message, the status and error code.
async Task<string> DescribeRefusalAsync(Func<Task> call)
{
    try
    {
        await call();
        return "served";
    }
    catch (CurlException failure)
    {
        Match refusal = Regex.Match(failure.Message, @"returned error (\d+): (\w+)");
        string status = refusal.Groups[1].Value;
        string errorCode = refusal.Groups[2].Value;
        return $"{failure.Code} {status} {errorCode}";
    }
}

record ListedObject(long Size, string ETag);
