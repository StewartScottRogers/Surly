// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs an S3 bucket that takes uploads of at most 12 MiB through surl-mcp, and uploads a file in
// parts with curl-mcp's curl tool: start, one put per part, complete. server.pem and server.key are in
// the folder.
// Run: dotnet run program.cs -- <case>
//   upload   11,000,000 bytes in 5 MiB parts, then what the bucket holds (the default)
//   huge     13,000,000 bytes in 5 MiB parts, over the limit
//   small    11,000,000 bytes in 1,000,000-byte parts
#:package ModelContextProtocol.Core@2.4.0

using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const int FiveMebibytes = 5 * 1024 * 1024;
const string AnswerFile = "work/answer";

string scenario = args.Length > 0 ? args[0] : "upload";
bool isOverTheLimit = scenario == "huge";

// The file to upload and the bucket folder, empty, both under the hosts' root.
string thisFolder = Directory.GetCurrentDirectory();
if (Directory.Exists("store"))
{
    Directory.Delete("store", recursive: true);
}

Directory.CreateDirectory(Path.Combine("store", "backups"));
Directory.CreateDirectory("work");
string objectKey = isOverTheLimit ? "huge.tar" : "backup.tar";
byte[] data = RandomNumberGenerator.GetBytes(isOverTheLimit ? 13_000_000 : 11_000_000);
File.WriteAllBytes(objectKey, data);

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The bucket server: TLS, one account, uploads allowed up to 12 MiB.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "s3://127.0.0.1:0" },
    ["arguments"] = new[] { "--directory", "store", "--cert", "server.pem", "--key", "server.key", "--user", "AKIAIOSFODNN7EXAMPLE:s3cret", "--allow-uploads", "--max-filesize", "12M" },
});
JsonElement startAnswer = started.StructuredContent!.Value;
string serverId = startAnswer.GetProperty("server_id").GetString()!;
int port = new Uri(startAnswer.GetProperty("bound_urls")[0].GetString()!).Port;
string objectUrl = $"https://backups.s3.us-east-1.amazonaws.com/{objectKey}";

string uploadId = await StartTheUploadAsync();
int partSize = scenario == "small" ? 1_000_000 : FiveMebibytes;
string? completion = await PutThePartsAsync(uploadId, partSize);
bool isStored = completion is not null && await CompleteTheUploadAsync(uploadId, completion);
if (!isStored)
{
    await AbortTheUploadAsync(uploadId);
}

await ShowWhatTheBucketHoldsAsync();
if (isStored)
{
    byte[] stored = File.ReadAllBytes(Path.Combine("store", "backups", objectKey));
    Console.WriteLine($"same as the file: {stored.AsSpan().SequenceEqual(data)}");
}

return 0;

async Task<McpClient> StartHostAsync(string command, string rootVariable)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = thisFolder },
    });
    return await McpClient.CreateAsync(transport);
}

// Start the upload; the answer, kept in a file, carries the UploadId.
async Task<string> StartTheUploadAsync()
{
    (string status, _) = await CurlAsync("-X", "POST", "-o", AnswerFile, "-w", "%{http_code}", objectUrl + "?uploads");
    Console.WriteLine($"initiate: {status}");
    return Regex.Match(File.ReadAllText(AnswerFile), "<UploadId>([^<]+)</UploadId>").Groups[1].Value;
}

// One put per part, the part's bytes in a file of its own; each answer's ETag names the part. Answers the
// completion's list of parts, or null when a part was refused.
async Task<string?> PutThePartsAsync(string upload, int sizeOfEachPart)
{
    string completion = "<CompleteMultipartUpload>";
    int partNumber = 0;
    for (int offset = 0; offset < data.Length; offset += sizeOfEachPart)
    {
        partNumber++;
        string partFile = $"work/part{partNumber}";
        File.WriteAllBytes(partFile, data[offset..Math.Min(offset + sizeOfEachPart, data.Length)]);
        string partUrl = $"{objectUrl}?partNumber={partNumber}&uploadId={upload}";
        (string status, string etag) = await CurlAsync("-T", partFile, "-o", AnswerFile, "-w", "%{http_code} %header{etag}", partUrl);
        Console.WriteLine($"part {partNumber}: {status}");
        if (status != "200")
        {
            return null;
        }

        completion += $"<Part><PartNumber>{partNumber}</PartNumber><ETag>{etag}</ETag></Part>";
    }

    return completion;
}

// Complete with every part's number and ETag.
async Task<bool> CompleteTheUploadAsync(string upload, string completion)
{
    File.WriteAllText("work/complete.xml", completion + "</CompleteMultipartUpload>");
    (string status, _) = await CurlAsync("--data-binary", "@work/complete.xml", "-o", AnswerFile, "-w", "%{http_code}", $"{objectUrl}?uploadId={upload}");
    Console.WriteLine($"complete: {status}");
    return status == "200";
}

// After a refusal: name it from the answer, then abort.
async Task AbortTheUploadAsync(string upload)
{
    string errorCode = Regex.Match(File.ReadAllText(AnswerFile), "<Code>([^<]+)</Code>").Groups[1].Value;
    Console.WriteLine($"refused: {errorCode}");
    (string status, _) = await CurlAsync("-X", "DELETE", "-o", AnswerFile, "-w", "%{http_code}", $"{objectUrl}?uploadId={upload}");
    Console.WriteLine($"abort: {status}");
}

// surl-mcp list_files: what the bucket holds, and each object's size.
async Task ShowWhatTheBucketHoldsAsync()
{
    CallToolResult listed = await surl.CallToolAsync("list_files", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/backups",
    });
    List<string> entries = listed.StructuredContent!.Value
        .GetProperty("entries")
        .EnumerateArray()
        .Select(entry => $"{entry.GetProperty("name").GetString()} {entry.GetProperty("byte_count").GetInt64()} bytes")
        .ToList();
    string holdings = entries.Count == 0 ? "nothing" : string.Join(", ", entries);
    Console.WriteLine($"bucket holds: {holdings}");
}

// One curl tool call, signed with SigV4 to the bucket's host name at the local port. Answers what -w printed,
// split at its first space.
async Task<(string Status, string Etag)> CurlAsync(params string[] words)
{
    string[] commonArguments = ["-s", "--max-time", "60", "--cacert", "server.pem", "--connect-to", $"::127.0.0.1:{port}", "--aws-sigv4", "aws:amz:us-east-1:s3", "-u", "AKIAIOSFODNN7EXAMPLE:s3cret"];
    string[] curlArguments = commonArguments.Concat(words).ToArray();
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    JsonElement outcome = JsonDocument.Parse(ran.Content.OfType<TextContentBlock>().Single().Text).RootElement;
    string printed = outcome.GetProperty("standardOutput").GetProperty("content").GetString() ?? "";
    int space = printed.IndexOf(' ');
    if (space < 0)
    {
        return (printed, "");
    }

    return (printed[..space], printed[(space + 1)..]);
}
