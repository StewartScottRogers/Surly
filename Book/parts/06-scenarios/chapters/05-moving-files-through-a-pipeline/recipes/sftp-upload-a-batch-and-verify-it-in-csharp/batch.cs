// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# file-based app: `dotnet run batch.cs -- SCENARIO`. host_key and host_key.pub come from setup: in recipe.yml.
//   all (the default), wrong-pin, missing, short, repaired, uploads-off, no-listing
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Security.Cryptography;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Protocols;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "all";

// The batch: four files, each with a name and bytes. Sizes are what the comparison checks.
var batch = new SortedDictionary<string, byte[]>(StringComparer.Ordinal)
{
    ["notes.txt"] = "release notes\n"u8.ToArray(),
    ["config.ini"] = "[app]\nname = demo\n"u8.ToArray(),
    ["data.csv"] = "id,name\n1,a\n2,b\n"u8.ToArray(),
    ["blob.bin"] = new byte[1500],
};
string[] firstThreeFiles = ["notes.txt", "config.ini", "data.csv"];
byte[] shortBlob = new byte[1000];

// The server: host key from setup, one account. Uploads and listings are on unless the scenario turns one off.
var options = new SurlServerOptions
{
    ListenUrls = { "sftp://127.0.0.1:0" },
    Accounts = { new SurlAccount("alice", "s3cret") },
    AllowUploads = scenario != "uploads-off",
    ListDirectories = scenario != "no-listing",
};
options.HostKeyFiles.Add("host_key");
await using SurlServer server = await SurlServer.StartAsync(options);
await using CurlClient client = CurlClient.Create();

// The pin: the SHA-256 of the host key's blob, in base64 without padding, as ssh-keygen -l writes it.
// It is worked out from host_key.pub, so a different key would not match it.
string publicKeyLine = File.ReadAllText("host_key.pub");
byte[] hostKeyBlob = Convert.FromBase64String(publicKeyLine.Split(' ')[1]);
string pin = Convert.ToBase64String(SHA256.HashData(hostKeyBlob)).TrimEnd('=');
string wrongPin = new string('A', 43);

switch (scenario)
{
    case "all":
        await UploadWholeBatchAsync();
        await CompareWithServerAsync();
        break;
    case "wrong-pin":
        await UploadNotesAndReportAsync(wrongPin);
        break;
    case "missing":
        await UploadFirstThreeFilesAsync();
        await CompareWithServerAsync();
        break;
    case "short":
        await UploadFirstThreeFilesAsync();
        await UploadAsync("blob.bin", shortBlob, pin);
        await CompareWithServerAsync();
        break;
    case "repaired":
        await UploadFirstThreeFilesAsync();
        await UploadAsync("blob.bin", shortBlob, pin);
        await UploadWholeBatchAsync();
        await CompareWithServerAsync();
        break;
    case "uploads-off":
        await UploadNotesAndReportAsync(pin);
        break;
    case "no-listing":
        await UploadNotesAndReportAsync(pin);
        await CompareWithServerAsync();
        break;
}
return 0;

async Task UploadWholeBatchAsync()
{
    foreach ((string name, byte[] bytes) in batch)
    {
        await UploadAsync(name, bytes, pin);
    }
}

async Task UploadFirstThreeFilesAsync()
{
    foreach (string name in firstThreeFiles)
    {
        await UploadAsync(name, batch[name], pin);
    }
}

async Task UploadNotesAndReportAsync(string hostPin)
{
    string outcome = await UploadAsync("notes.txt", batch["notes.txt"], hostPin);
    Console.WriteLine($"upload: {outcome}");
}

CurlRequest CreateRequest(HttpMethod method, string path, string hostPin) => new(method, $"{server.BoundUrl}{path}")
{
    Authentication = new CurlAuthenticationOptions { UserName = "alice", Password = "s3cret" },
    Ssh = new CurlSshOptions { HostPublicKeySha256 = hostPin },
};

// curl -T --ftp-create-dirs: one file into /inbox/. The answer is "ok" or the code that refused it.
async Task<string> UploadAsync(string name, byte[] bytes, string hostPin)
{
    CurlRequest request = CreateRequest(HttpMethod.Put, $"inbox/{name}", hostPin) with
    {
        Body = bytes,
        Ftp = new CurlFtpOptions { CreateMissingDirectories = FtpCreateMissingDirectories.Create },
    };

    try
    {
        await client.SendAsync(request, CancellationToken.None);
        return "ok";
    }
    catch (CurlException refusal)
    {
        return DescribeRefusal(refusal);
    }
}

string DescribeRefusal(CurlException refusal) => $"{refusal.Code} ({(int)refusal.Code})";

// The server's side: the long listing of /inbox/, one "name size" pair for each file.
async Task<Dictionary<string, long>> ReadServerListingAsync()
{
    CurlResponse response = await client.SendAsync(CreateRequest(HttpMethod.Get, "inbox/", pin), CancellationToken.None);
    await using Stream body = response.Body;
    string listing = await new StreamReader(body).ReadToEndAsync();

    return listing
        .Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.TrimEnd('\r').Split(' ', StringSplitOptions.RemoveEmptyEntries))
        .ToDictionary(fields => fields[^1], fields => long.Parse(fields[4]));
}

// Every name and size of the local batch against the listing: what matched, or what did not.
async Task CompareWithServerAsync()
{
    Dictionary<string, long> remoteSizes;
    try
    {
        remoteSizes = await ReadServerListingAsync();
    }
    catch (CurlException refusal)
    {
        Console.WriteLine($"listing refused: {DescribeRefusal(refusal)}");
        return;
    }

    List<string> problems = FindProblems(remoteSizes);
    if (problems.Count > 0)
    {
        problems.ForEach(Console.WriteLine);
        return;
    }

    IEnumerable<string> matchedFiles = remoteSizes
        .OrderBy(remote => remote.Key, StringComparer.Ordinal)
        .Select(remote => $"{remote.Key} {remote.Value}");
    Console.WriteLine($"all {batch.Count} files match: {string.Join(", ", matchedFiles)}");
}

List<string> FindProblems(Dictionary<string, long> remoteSizes)
{
    var problems = new List<string>();
    foreach ((string name, byte[] bytes) in batch)
    {
        if (!remoteSizes.TryGetValue(name, out long remoteSize))
        {
            problems.Add($"missing: {name} ({bytes.Length})");
            continue;
        }

        if (remoteSize != bytes.Length)
        {
            problems.Add($"size: {name} local {bytes.Length}, remote {remoteSize}");
        }
    }

    IEnumerable<string> extraFiles = remoteSizes.Keys
        .Where(name => !batch.ContainsKey(name))
        .Select(name => $"extra: {name}");
    problems.AddRange(extraFiles);
    return problems;
}
