// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# test of an app's multipart upload to S3: Surl.Api hosts a bucket that takes uploads of at most
// 12 MiB, and Curl.Api starts an upload, puts the parts and completes it. server.pem and server.key are
// in the folder.
// Run: dotnet run program.cs [-- <case>]
//   upload   11,000,000 bytes in 5 MiB parts, then read back from the store (the default)
//   huge     13,000,000 bytes in 5 MiB parts, over the limit
//   single   13,000,000 bytes in one put
//   small    11,000,000 bytes in 1,000,000-byte parts
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Curl.Api;
using Surl.Api;

const string BucketUrl = "https://backups.s3.us-east-1.amazonaws.com/";
const int FiveMebibytes = 5 * 1024 * 1024;

string scenario = args.Length > 0 ? args[0] : "upload";
bool isOverTheLimit = scenario is "huge" or "single";

// The bucket backups, empty, taking signed uploads of at most 12 MiB (12,582,912 bytes).
var options = new SurlServerOptions
{
    ListenUrls = { "s3://127.0.0.1:0" },
    CertificateFile = "server.pem",
    KeyFile = "server.key",
    Accounts = { new SurlAccount("AKIAIOSFODNN7EXAMPLE", "s3cret") },
    AllowUploads = true,
    MaxFileSize = 12 * 1024 * 1024,
};
options.Files["backups/.keep"] = [];
await using SurlServer server = await SurlServer.StartAsync(options);

// Each request goes to the bucket's own host name at the local port, signed with SigV4.
await using CurlClient client = CurlClient.Create(new CurlClientOptions { Timeout = TimeSpan.FromSeconds(60) });
var toTheLocalServer = new CurlNetworkOptions { ConnectTo = [$"::127.0.0.1:{server.BoundUrl.Port}"] };
var trustTheServerCertificate = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = File.ReadAllBytes("server.pem") },
};
var sigV4Signing = new CurlAuthenticationOptions
{
    UserName = "AKIAIOSFODNN7EXAMPLE",
    Password = "s3cret",
    AwsSigV4 = "aws:amz:us-east-1:s3",
};

byte[] file = RandomNumberGenerator.GetBytes(isOverTheLimit ? 13_000_000 : 11_000_000);

if (scenario == "single")
{
    (int status, string body, _) = await SendAsync(HttpMethod.Put, "huge.tar", file);
    Console.WriteLine($"put: {status} {ErrorCode(body)}");
    return 0;
}

string objectKey = scenario == "huge" ? "huge.tar" : "backup.tar";
int partSize = scenario == "small" ? 1_000_000 : FiveMebibytes;
bool isStored = await UploadInPartsAsync(objectKey, file, partSize);
if (isStored)
{
    await ShowTheStoredObjectAsync(objectKey);
}
else
{
    await ShowWhatTheBucketHoldsAsync();
}

return 0;

// Read back from the server's store, not over S3.
async Task ShowTheStoredObjectAsync(string key)
{
    SurlFileContents kept = await server.Files.ReadAsync($"/backups/{key}");
    bool isSameAsTheFile = kept.Bytes.Span.SequenceEqual(file);
    Console.WriteLine($"stored: {kept.Bytes.Length} bytes, same as the file: {isSameAsTheFile}");
}

async Task ShowWhatTheBucketHoldsAsync()
{
    SurlFolderPage page = await server.Files.ListAsync("/backups");
    IEnumerable<string> objectNames = page.Entries
        .Select(entry => entry.Name)
        .Where(name => name != ".keep")
        .DefaultIfEmpty("nothing");
    Console.WriteLine($"bucket holds: {string.Join(", ", objectNames)}");
}

// The app's uploader: start, one put per part, complete with each part's number and ETag. When a part
// or the completion is refused it aborts the upload; it does not check the answer to the start.
async Task<bool> UploadInPartsAsync(string key, byte[] data, int sizeOfEachPart)
{
    (int status, string body, _) = await SendAsync(HttpMethod.Post, $"{key}?uploads", null);
    string uploadId = Regex.Match(body, "<UploadId>([^<]+)</UploadId>").Groups[1].Value;
    Console.WriteLine($"initiate: {status}");

    var completion = new StringBuilder("<CompleteMultipartUpload>");
    int partNumber = 0;
    for (int offset = 0; offset < data.Length; offset += sizeOfEachPart)
    {
        partNumber++;
        byte[] part = data[offset..Math.Min(offset + sizeOfEachPart, data.Length)];
        (status, body, string? etag) = await SendAsync(HttpMethod.Put, $"{key}?partNumber={partNumber}&uploadId={uploadId}", part);
        Console.WriteLine($"part {partNumber}: {status}");
        if (status != 200)
        {
            return await AbortAsync(key, uploadId, body);
        }

        completion.Append($"<Part><PartNumber>{partNumber}</PartNumber><ETag>{etag}</ETag></Part>");
    }

    completion.Append("</CompleteMultipartUpload>");
    byte[] completionBody = Encoding.UTF8.GetBytes(completion.ToString());
    (status, body, _) = await SendAsync(HttpMethod.Post, $"{key}?uploadId={uploadId}", completionBody);
    Console.WriteLine($"complete: {status}");
    if (status != 200)
    {
        return await AbortAsync(key, uploadId, body);
    }

    return true;
}

async Task<bool> AbortAsync(string key, string uploadId, string refusal)
{
    Console.WriteLine($"refused: {ErrorCode(refusal)}");
    (int status, _, _) = await SendAsync(HttpMethod.Delete, $"{key}?uploadId={uploadId}", null);
    Console.WriteLine($"abort: {status}");
    return false;
}

// One signed request. Over HTTPS an S3 refusal is an ordinary response with an XML Error body.
async Task<(int Status, string Body, string? ETag)> SendAsync(HttpMethod method, string path, byte[]? body)
{
    var request = new CurlRequest(method, BucketUrl + path)
    {
        Network = toTheLocalServer,
        Tls = trustTheServerCertificate,
        Authentication = sigV4Signing,
    };
    if (body is not null)
    {
        request = request with { Body = body };
    }

    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream responseStream = response.Body;
    string responseText = await new StreamReader(responseStream).ReadToEndAsync();
    string? etag = response.Headers
        .FirstOrDefault(header => header.Key.Equals("ETag", StringComparison.OrdinalIgnoreCase))
        .Value;
    return (response.StatusCode, responseText, etag);
}

static string ErrorCode(string body)
{
    return Regex.Match(body, "<Code>([^<]+)</Code>").Groups[1].Value;
}
