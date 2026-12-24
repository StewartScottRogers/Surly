// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of per-account rights on a share: the editors group may write the share team, the
// readers group may only read it. The test uploads as an editor and as a reader over FTP and
// passes when the first lands in the folder and the second is refused.
// Run: dotnet run share-rights.cs [-- <case>]
//   (no argument)  an editor's upload and a reader's, then a read by the reader
//   http           the reader's read and upload over HTTP
//   outsider       an account in neither group
//   anonymous      a second server with AllowAnonymous: no login, then Ed's login
//   plaintext      a server without AllowPlaintextAuthentication: Ed's login
//   bare           a grant that names the group without its @
//   unchecked      a server with AllowAnonymous: Ed's login with a wrong password
//   no-uploads     a server without AllowUploads: Ed's upload
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "";

// The shared folder, made fresh for the test, with one file in it.
string teamFolder = Directory.CreateTempSubdirectory("team-").FullName;
File.WriteAllText(Path.Combine(teamFolder, "plan.txt"), "plan v1\n");

await using SurlServer? server = await StartServerOrReportAsync(BuildServerOptions(scenario, teamFolder));
if (server is null)
{
    return 2;
}

string ftpTeamUrl = $"{server.BoundUrls[0]}team/";
string httpTeamUrl = $"{server.BoundUrls[1]}team/";
await using CurlClient client = CurlClient.Create();

switch (scenario)
{
    case "":
        return await TestEditorsWriteAndReadersOnlyReadAsync();
    case "http":
        Console.WriteLine($"rita GET plan.txt: {await SendAsync(httpTeamUrl + "plan.txt", "rita", null)}");
        Console.WriteLine($"rita PUT late.txt: {await SendAsync(httpTeamUrl + "late.txt", "rita", "a reader's edit\n")}");
        break;
    case "outsider":
        Console.WriteLine($"gus reads plan.txt: {await SendAsync(ftpTeamUrl + "plan.txt", "gus", null)}");
        break;
    case "anonymous":
        Console.WriteLine($"no login reads plan.txt: {await SendAsync(ftpTeamUrl + "plan.txt", null, null)}");
        Console.WriteLine($"ed reads plan.txt: {await SendAsync(ftpTeamUrl + "plan.txt", "ed", null)}");
        break;
    case "plaintext":
        Console.WriteLine($"ed reads plan.txt: {await SendAsync(ftpTeamUrl + "plan.txt", "ed", null)}");
        break;
    case "unchecked":
        string readWithWrongPassword = await SendAsync(ftpTeamUrl + "plan.txt", "ed", null, "wrong");
        Console.WriteLine($"ed with a wrong password reads plan.txt: {readWithWrongPassword}");
        break;
    case "no-uploads":
        Console.WriteLine($"ed uploads draft.txt: {await SendAsync(ftpTeamUrl + "draft.txt", "ed", "draft from ed\n")}");
        IEnumerable<string?> namesOnDisk = Directory.GetFiles(teamFolder).Select(Path.GetFileName);
        Console.WriteLine($"in the folder: {string.Join(", ", namesOnDisk)}");
        break;
}

return 0;

// Four accounts, two groups, one share with a grant for each group; FTP and HTTP on free ports.
static SurlServerOptions BuildServerOptions(string scenario, string teamFolder)
{
    string grant = scenario == "bare" ? "team=editors:rw" : "team=@editors:rw,@readers:r";
    return new SurlServerOptions
    {
        ListenUrls = { "ftp://127.0.0.1:0", "http://127.0.0.1:0" },
        Accounts =
        {
            new SurlAccount("ed", "edpass"),
            new SurlAccount("erin", "erinpass"),
            new SurlAccount("rita", "ritapass"),
            new SurlAccount("gus", "guspass"),
        },
        Groups = { "editors=ed,erin", "readers=rita" },
        Shares = { "team=" + teamFolder },
        ShareAccess = { grant },
        AllowUploads = scenario != "no-uploads",
        AllowPlaintextAuthentication = scenario != "plaintext",
        AllowAnonymous = scenario is "anonymous" or "unchecked",
    };
}

// The server, or null after printing why surl refused to start it.
static async Task<SurlServer?> StartServerOrReportAsync(SurlServerOptions options)
{
    try
    {
        return await SurlServer.StartAsync(options);
    }
    catch (SurlServerStartException refused)
    {
        Console.WriteLine($"refused: {refused.ExitCode} {refused.Lines[0]}");
        return null;
    }
}

async Task<int> TestEditorsWriteAndReadersOnlyReadAsync()
{
    Console.WriteLine($"ed uploads draft.txt: {await SendAsync(ftpTeamUrl + "draft.txt", "ed", "draft from ed\n")}");
    Console.WriteLine($"rita uploads late.txt: {await SendAsync(ftpTeamUrl + "late.txt", "rita", "a reader's edit\n")}");
    Console.WriteLine($"rita reads plan.txt: {await SendAsync(ftpTeamUrl + "plan.txt", "rita", null)}");

    string[] namesOnDisk = Directory.GetFiles(teamFolder)
        .Select(Path.GetFileName)
        .Order(StringComparer.Ordinal)
        .ToArray()!;
    Console.WriteLine($"in the folder: {string.Join(", ", namesOnDisk)}");

    bool hasEditorsUpload = File.Exists(Path.Combine(teamFolder, "draft.txt"));
    bool hasReadersUpload = File.Exists(Path.Combine(teamFolder, "late.txt"));
    bool hasPassed = hasEditorsUpload && !hasReadersUpload;
    if (!hasPassed)
    {
        Console.WriteLine("FAIL");
        return 1;
    }

    Console.WriteLine("PASS: editors write, readers only read");
    return 0;
}

// One request: a GET, or a PUT of the upload text; with a user name, that account logs in, with the
// user's name and "pass" as the password unless one is given. Answers what a GET read, the status
// of a PUT, or the CurlException's code.
async Task<string> SendAsync(string url, string? userName, string? uploadText, string? password = null)
{
    bool isUpload = uploadText is not null;
    CurlAuthenticationOptions? login = userName is null
        ? null
        : new CurlAuthenticationOptions { UserName = userName, Password = password ?? userName + "pass" };
    var request = new CurlRequest(isUpload ? HttpMethod.Put : HttpMethod.Get, url)
    {
        Authentication = login,
        Body = isUpload ? CurlContent.FromBytes(Encoding.ASCII.GetBytes(uploadText!)) : null,
    };

    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string bodyText = await new StreamReader(body).ReadToEndAsync();
        return isUpload ? $"{response.StatusCode}" : bodyText.TrimEnd();
    }
    catch (CurlException failure)
    {
        return $"refused, {failure.Code} ({(int)failure.Code})";
    }
}
