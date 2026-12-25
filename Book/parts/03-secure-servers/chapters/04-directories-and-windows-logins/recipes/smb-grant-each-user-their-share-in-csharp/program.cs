// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Serves a folder as the SMB share "reports" with per-account grants using Surl.Api, and tries the
// accounts with Curl.Api: the reader's upload is refused, the writer's kept.
// Run: dotnet run program.cs -- grants    (also: no-uploads, group)
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Authentication;
using Surl.Api;

// grants: the recipe. no-uploads: the same grants without AllowUploads. group: rw goes to a group.
string mode = args[0];

// The folder behind the share, and a second folder that no grant names.
string root = Path.Combine(Path.GetTempPath(), "smb-grants-" + Guid.NewGuid().ToString("N"));
string reports = Path.Combine(root, "reports");
string other = Path.Combine(root, "other");
Directory.CreateDirectory(reports);
Directory.CreateDirectory(other);
File.WriteAllText(Path.Combine(reports, "q1.txt"), "q1 numbers\n");
File.WriteAllText(Path.Combine(other, "o.txt"), "open to all\n");

var options = new SurlServerOptions
{
    ListenUrls = { "smb://127.0.0.1:0" },
    Shares = { "reports=" + reports, "other=" + other },
    Accounts = { new SurlAccount("reader", "r3ad"), new SurlAccount("writer", "wr1te"), new SurlAccount("carol", "c4rol") },
    AuthenticationMethods = ["ntlmv1"],
    AllowUploads = mode != "no-uploads",
};
GrantAccessToReports(options, mode);

await using SurlServer server = await SurlServer.StartAsync(options);
string smbUrl = server.BoundUrls[0].ToString();

await using CurlClient client = CurlClient.Create();

if (mode == "grants")
{
    await TryEveryGrantAsync();
    return 0;
}

await TryWriterAndReaderAsync();
return 0;

async Task TryEveryGrantAsync()
{
    Console.WriteLine($"writer uploads: {await TryAsAccountAsync("writer", "wr1te", "reports/new.txt", "q2 numbers\n")}");
    Console.WriteLine($"on disk: {DescribeFileOnDisk(reports, "new.txt")}");
    Console.WriteLine($"reader reads: {await TryAsAccountAsync("reader", "r3ad", "reports/q1.txt")}");
    Console.WriteLine($"reader reads new: {await TryAsAccountAsync("reader", "r3ad", "reports/new.txt")}");
    Console.WriteLine($"reader uploads: {await TryAsAccountAsync("reader", "r3ad", "reports/draft.txt", "unfinished\n")}");
    Console.WriteLine($"on disk: {DescribeFileOnDisk(reports, "draft.txt")}");
    Console.WriteLine($"carol reads: {await TryAsAccountAsync("carol", "c4rol", "reports/q1.txt")}");
    Console.WriteLine($"carol uploads: {await TryAsAccountAsync("carol", "c4rol", "reports/carol.txt", "x\n")}");
    Console.WriteLine($"carol reads other: {await TryAsAccountAsync("carol", "c4rol", "other/o.txt")}");
    Console.WriteLine($"carol uploads other: {await TryAsAccountAsync("carol", "c4rol", "other/draft.txt", "unfinished\n")}");
    Console.WriteLine($"on disk: {DescribeFileOnDisk(other, "draft.txt")}");
    Console.WriteLine($"wrong password: {await TryAsAccountAsync("writer", "wrong", "reports/q1.txt")}");
}

async Task TryWriterAndReaderAsync()
{
    Console.WriteLine($"writer uploads: {await TryAsAccountAsync("writer", "wr1te", "reports/new.txt", "q2 numbers\n")}");
    Console.WriteLine($"reader uploads: {await TryAsAccountAsync("reader", "r3ad", "reports/draft.txt", "unfinished\n")}");
    Console.WriteLine($"reader reads: {await TryAsAccountAsync("reader", "r3ad", "reports/q1.txt")}");
}

// One request as one account: text to upload makes it an upload. The answer is the body read back, "stored"
// for an upload that threw nothing (SMB has no status), or the CurlException's code.
async Task<string> TryAsAccountAsync(string user, string password, string path, string? uploadText = null)
{
    bool isUpload = uploadText is not null;
    CurlRequest request = BuildRequest(smbUrl + path, user, password, uploadText);
    try
    {
        string answerText = await ReadBodyAsync(client, request);
        return isUpload ? "stored" : answerText.Trim();
    }
    catch (CurlException failure)
    {
        return $"CurlException {(int)failure.Code} {failure.Code}";
    }
}

// The group run grants rw to the group editors, which holds writer; the others grant it to writer by name.
static void GrantAccessToReports(SurlServerOptions options, string mode)
{
    bool isWriteGrantedToGroup = mode == "group";
    if (isWriteGrantedToGroup)
    {
        options.Groups.Add("editors=writer");
        options.ShareAccess.Add("reports=reader:r,@editors:rw");
        return;
    }

    options.ShareAccess.Add("reports=reader:r,writer:rw");
}

static CurlRequest BuildRequest(string url, string user, string password, string? uploadText)
{
    HttpMethod method = uploadText is null ? HttpMethod.Get : HttpMethod.Put;
    var request = new CurlRequest(method, url)
    {
        Authentication = new CurlAuthenticationOptions { UserName = user, Password = password },
    };
    if (uploadText is null)
    {
        return request;
    }

    return request with { Body = Encoding.UTF8.GetBytes(uploadText) };
}

static async Task<string> ReadBodyAsync(CurlClient client, CurlRequest request)
{
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    return await new StreamReader(body).ReadToEndAsync();
}

static string DescribeFileOnDisk(string folder, string fileName)
{
    string filePath = Path.Combine(folder, fileName);
    if (!File.Exists(filePath))
    {
        return "no file";
    }

    return File.ReadAllText(filePath).Trim();
}
