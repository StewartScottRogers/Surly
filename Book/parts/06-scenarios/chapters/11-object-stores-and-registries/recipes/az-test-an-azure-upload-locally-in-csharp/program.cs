// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of an app's Azure blob upload against a stand-in: Surl.Api serves az as plain HTTP with a Bearer
// token, and Curl.Api puts and gets blobs over http:// as an Azure SDK pointed at an emulator would.
// Run: dotnet run program.cs [-- <case>]
//   put (default)  put a blob, then read the stored file from the server
//   get-back       put a blob, then get it back over HTTP
//   md5            compare the put answer's Content-MD5 with the file's own hash
//   listed         list the container after a put
//   no-token, wrong-token, version-header, blob-type-header, missing-blob   refusals
//   uploads-off, uploads-off-reads   a server with uploads off: a put, then a get
//   plaintext-auth   a server without AllowPlaintextAuthentication
//   no-certificate   a server without --az-plaintext
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Security.Cryptography;
using System.Text;
using Curl.Api;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "put";
byte[] noteContents = "uploaded over az\n"u8.ToArray();
const string BlobPath = "/photos/note.txt";

SurlServerOptions options = DescribeTheStandIn();
SurlServer server;
try
{
    server = await SurlServer.StartAsync(options);
}
catch (SurlServerStartException refused)
{
    Console.WriteLine($"start refused: exit {(int)refused.ExitCode}, {refused.Lines[0]}");
    return 0;
}

await using (server)
await using (CurlClient client = CurlClient.Create())
{
    // BoundUrl is az://127.0.0.1:port/; the plain-HTTP endpoint is the same address under http://.
    string endpoint = $"http://127.0.0.1:{server.BoundUrl.Port}";
    string token = scenario == "wrong-token" ? "t0ken-xyz" : "t0ken-abc";
    var blobs = new AzureBlobCaller(client, endpoint, token, scenario);

    switch (scenario)
    {
        case "get-back":
            await GetTheBlobBackAsync(blobs);
            break;
        case "md5":
            await CompareTheContentHashAsync(blobs);
            break;
        case "listed":
            await ListTheContainerAsync(blobs);
            break;
        case "missing-blob":
            await GetAMissingBlobAsync(blobs);
            break;
        case "uploads-off-reads":
            await GetTheSeededBlobAsync(blobs);
            break;
        default:
            // put, and every refusal of a put.
            await PutTheBlobAsync(blobs, server);
            break;
    }
}

return 0;

// The stand-in: one Bearer token (an account with an empty name), uploads and listings on.
SurlServerOptions DescribeTheStandIn()
{
    bool areUploadsOff = scenario is "uploads-off" or "uploads-off-reads";
    var standIn = new SurlServerOptions
    {
        ListenUrls = { "az://127.0.0.1:0" },
        AllowUploads = !areUploadsOff,
        ListDirectories = true,
        AllowPlaintextAuthentication = scenario != "plaintext-auth",
    };
    if (scenario != "no-certificate")
    {
        standIn.AdditionalArguments.Add("--az-plaintext");
    }

    standIn.Accounts.Add(new SurlAccount("", "t0ken-abc"));
    standIn.Files["photos/seed.txt"] = "already here\n"u8.ToArray();
    return standIn;
}

async Task GetTheBlobBackAsync(AzureBlobCaller blobs)
{
    await blobs.PutAsync(BlobPath, noteContents);
    CurlResponse answer = await blobs.GetAsync(BlobPath);
    string body = await AzureBlobCaller.ReadBodyAsync(answer);
    Console.WriteLine($"get: {answer.StatusCode} {body.TrimEnd()}");
}

async Task CompareTheContentHashAsync(AzureBlobCaller blobs)
{
    CurlResponse answer = await blobs.PutAsync(BlobPath, noteContents);
    string contentHash = AzureBlobCaller.HeaderValue(answer, "Content-MD5");
    string ownHash = Convert.ToBase64String(MD5.HashData(noteContents));
    Console.WriteLine($"put: {answer.StatusCode}");
    Console.WriteLine($"Content-MD5: {contentHash}");
    Console.WriteLine($"the file's own hash agrees: {contentHash == ownHash}");
}

async Task ListTheContainerAsync(AzureBlobCaller blobs)
{
    await blobs.PutAsync(BlobPath, noteContents);
    CurlResponse listing = await blobs.GetAsync("/photos?restype=container&comp=list");
    string listingXml = await AzureBlobCaller.ReadBodyAsync(listing);
    Console.WriteLine($"list: {listing.StatusCode}");
    foreach (string blobName in new[] { "note.txt", "seed.txt" })
    {
        bool isListed = listingXml.Contains($"<Name>{blobName}</Name>");
        Console.WriteLine($"{blobName} listed: {isListed}");
    }
}

async Task GetAMissingBlobAsync(AzureBlobCaller blobs)
{
    CurlResponse answer = await blobs.GetAsync("/photos/other.txt");
    Console.WriteLine($"get: {answer.StatusCode} {AzureBlobCaller.HeaderValue(answer, "x-ms-error-code")}");
}

async Task GetTheSeededBlobAsync(AzureBlobCaller blobs)
{
    CurlResponse answer = await blobs.GetAsync("/photos/seed.txt");
    string body = await AzureBlobCaller.ReadBodyAsync(answer);
    Console.WriteLine($"get: {answer.StatusCode} {body.TrimEnd()}");
}

async Task PutTheBlobAsync(AzureBlobCaller blobs, SurlServer standIn)
{
    CurlResponse answer = await blobs.PutAsync(BlobPath, noteContents);
    string errorCode = AzureBlobCaller.HeaderValue(answer, "x-ms-error-code");
    string errorSuffix = errorCode.Length > 0 ? $" {errorCode}" : "";
    Console.WriteLine($"put: {answer.StatusCode}{errorSuffix}");
    if (scenario != "put")
    {
        return;
    }

    // The test reads what the stand-in stored, with no HTTP in between.
    SurlFileContents stored = await standIn.Files.ReadAsync(BlobPath);
    bool isIdenticalToTheUpload = stored.Bytes.Span.SequenceEqual(noteContents);
    Console.WriteLine($"stored {stored.Bytes.Length} bytes, identical to the upload: {isIdenticalToTheUpload}");
}

// Sends each request as an Azure SDK does: the REST version, the blob type for a put, the Bearer token.
// A refusal scenario leaves out the one header it names.
sealed class AzureBlobCaller(CurlClient client, string endpoint, string token, string scenario)
{
    public Task<CurlResponse> GetAsync(string path) => SendAsync(HttpMethod.Get, path, upload: null);

    public Task<CurlResponse> PutAsync(string path, byte[] upload) => SendAsync(HttpMethod.Put, path, upload);

    // The value of a response header, whatever its case, or an empty string.
    public static string HeaderValue(CurlResponse response, string name)
    {
        KeyValuePair<string, string> header = response.Headers
            .FirstOrDefault(h => h.Key.Equals(name, StringComparison.OrdinalIgnoreCase));
        return header.Value ?? "";
    }

    public static async Task<string> ReadBodyAsync(CurlResponse response)
    {
        await using Stream body = response.Body;
        return await new StreamReader(body).ReadToEndAsync();
    }

    private async Task<CurlResponse> SendAsync(HttpMethod method, string path, byte[]? upload)
    {
        bool isPut = upload is not null;
        var headers = new List<KeyValuePair<string, string>>();
        if (scenario != "version-header")
        {
            headers.Add(new("x-ms-version", "2023-11-03"));
        }

        if (isPut && scenario != "blob-type-header")
        {
            headers.Add(new("x-ms-blob-type", "BlockBlob"));
        }

        if (scenario != "no-token")
        {
            headers.Add(new("Authorization", $"Bearer {token}"));
        }

        var request = new CurlRequest(method, endpoint + path)
        {
            Headers = headers,
            Body = isPut ? CurlContent.FromBytes(upload!) : null,
        };
        return await client.SendAsync(request, CancellationToken.None);
    }
}
