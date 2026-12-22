// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of an app that uploads a file resumably: the stand-in upload server breaks the first
// append after 40 bytes, Curl.Api resumes it from the offset the server reports, and the test
// reads back what the server holds and what it saw.
// Run: dotnet run program.cs -- <case> <stand-in url>
//   tus          upload to a server that offers tus (the default)
//   draft        upload to a server that offers nothing, so the IETF draft is used
//   plain        the same upload without the extension option
//   gives-up     a server that breaks every append
//   no-location  a creation the server answers with no Location
//   misspelt     an extension option name that does not exist
//   surl         Surl.Api as the server, which has no resumable upload
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string caseName = args.Length > 0 ? args[0] : "tus";
string standInUrl = args.Length > 1 ? args[1] : "http://127.0.0.1:8080/";

const string ReportText =
    "Quarterly report, part one: sales rose in the north.\n" +
    "Part two: the south held steady.\n" +
    "Part three: costs fell.\n";
byte[] report = Encoding.ASCII.GetBytes(ReportText);

await using CurlClient client = CurlClient.Create();

UploadPlan plan = ChoosePlan(caseName);
SurlServer? surlServer = null;
try
{
    if (caseName == "surl")
    {
        surlServer = await StartSurlWithUploadsAsync();
        standInUrl = surlServer.BoundUrl.ToString();
    }

    string uploadUrl = $"{standInUrl}{plan.UploadPath}";

    var upload = new CurlRequest(HttpMethod.Put, uploadUrl)
    {
        Body = CurlContent.FromBytes(report),
        ExtensionOptions = plan.ExtensionOptions,
    };

    try
    {
        CurlResponse response = await client.SendAsync(upload, CancellationToken.None);
        await using Stream responseBody = response.Body;
        Console.WriteLine(response.StatusCode);
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"curl error {(int)failure.Code} ({failure.Code}): {failure.Message}");
        return (int)failure.Code;
    }

    if (plan.IsFollowedByReadBack)
    {
        Console.Write(await ReadTextAsync(client, $"{standInUrl}files/{plan.Name}"));
        Console.WriteLine("seen by the server:");
        Console.Write(await ReadTextAsync(client, $"{standInUrl}log/{plan.Name}"));
    }

    return 0;
}
finally
{
    if (surlServer is not null)
    {
        await surlServer.DisposeAsync();
    }
}

static UploadPlan ChoosePlan(string caseName)
{
    KeyValuePair<string, string?>[] resumable = [new("resumable-upload", null)];
    return caseName switch
    {
        "tus" => new UploadPlan("report.txt", "tus/report.txt", resumable, IsFollowedByReadBack: true),
        "draft" => new UploadPlan("draft-report.txt", "draft/draft-report.txt", resumable, IsFollowedByReadBack: true),
        "plain" => new UploadPlan("plain.txt", "tus/plain.txt", [], IsFollowedByReadBack: false),
        "gives-up" => new UploadPlan("always-a.txt", "tus/always-a.txt", resumable, IsFollowedByReadBack: false),
        "no-location" => new UploadPlan("report.txt", "no-location/report.txt", resumable, IsFollowedByReadBack: false),
        "misspelt" => new UploadPlan("report.txt", "tus/report.txt", [new("resumable-uplaod", null)], IsFollowedByReadBack: false),
        "surl" => new UploadPlan("report.txt", "report.txt", resumable, IsFollowedByReadBack: false),
        _ => throw new ArgumentException($"unknown case: {caseName}"),
    };
}

static async Task<SurlServer> StartSurlWithUploadsAsync()
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "http://127.0.0.1:0" },
        AllowUploads = true,
        AllowAnonymous = true,
    };
    return await SurlServer.StartAsync(options);
}

static async Task<string> ReadTextAsync(CurlClient client, string url)
{
    CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, url), CancellationToken.None);
    await using Stream body = response.Body;
    return await new StreamReader(body).ReadToEndAsync();
}

// What one case uploads, where, and with which extension options.
record UploadPlan(
    string Name,
    string UploadPath,
    IReadOnlyList<KeyValuePair<string, string?>> ExtensionOptions,
    bool IsFollowedByReadBack);
