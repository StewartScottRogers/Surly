// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent reruns a failed test run with the seed its log printed: surl-mcp starts an S3 endpoint
// with --random-seed, curl-mcp runs the app's multipart upload, and read_file shows what was stored.
// Run: dotnet run rerun.cs [-- <seed> [probe] | nonces | bad-seed]
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

if (args is ["nonces"])
{
    await CompareNoncesAsync();
    return 0;
}

if (args is ["bad-seed"])
{
    await StartWithABadSeedAsync();
    return 2;
}

// The seed the failed run's log printed.
string seed = args[0];
Console.WriteLine($"seed={seed}");
CallToolResult started = await StartAsync("s3://127.0.0.1:0", "--random-seed", seed, "--s3-plaintext",
    "--user", "AKIAIOSFODNN7EXAMPLE:s3cret", "--allow-uploads");
JsonElement server = started.StructuredContent!.Value;
string serverId = server.GetProperty("server_id").GetString()!;
string endpoint = server.GetProperty("bound_urls")[0].GetString()!.Replace("s3://", "http://");

// A readiness check that connects is one more exchange before the app's.
if (args is [_, "probe"])
{
    await CurlAsync("-s", "-o", "probe.out", endpoint);
}

int uploadExitCode = await UploadBigFileAsync(endpoint);
await PrintWhatTheServerStoredAsync(serverId);
return uploadExitCode;

async Task<McpClient> StartHostAsync(string command, string rootVariable)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = workingFolder },
    });
    return await McpClient.CreateAsync(transport);
}

// Two HTTP servers with the same seed and one account: compare their Digest nonces.
async Task CompareNoncesAsync()
{
    string firstNonce = await FirstDigestNonceAsync();
    string secondNonce = await FirstDigestNonceAsync();
    Console.WriteLine($"same seed, same nonce: {firstNonce == secondNonce}");
}

async Task StartWithABadSeedAsync()
{
    CallToolResult refused = await StartAsync("http://127.0.0.1:0", "--random-seed", "soon");
    JsonElement refusal = refused.StructuredContent!.Value;
    bool isToolError = refused.IsError is true;
    Console.WriteLine($"tool error {isToolError}: exit_code {refusal.GetProperty("exit_code")}, {refusal.GetProperty("lines")[0]}");
}

// The app under test: a multipart upload of big.bin into the photos bucket, each step signed.
async Task<int> UploadBigFileAsync(string endpointUrl)
{
    string[] signing = ["--aws-sigv4", "aws:amz:us-east-1:s3", "-u", "AKIAIOSFODNN7EXAMPLE:s3cret"];
    string objectUrl = endpointUrl + "photos/big.bin";

    (_, string initiateAnswer) = await CurlAsync([.. signing, "-sS", "-X", "POST", objectUrl + "?uploads"]);
    string uploadId = Regex.Match(initiateAnswer, "<UploadId>([0-9a-f]+)</UploadId>").Groups[1].Value;
    Console.WriteLine($"upload {uploadId}");

    // The bug the test run trips over, standing in for your app's: it uses the upload ID as a
    // name, and a name may not begin with a digit. Only some IDs bring it out.
    if (char.IsAsciiDigit(uploadId[0]))
    {
        Console.WriteLine($"failed: upload {uploadId} cannot be named");
        return 1;
    }

    File.WriteAllText("part1.bin", "part one\n");
    (_, string partHeaders) = await CurlAsync([.. signing, "-sS", "-D", "-", "-o", "part1.out", "-T", "part1.bin",
        $"{objectUrl}?partNumber=1&uploadId={uploadId}"]);
    string etag = Regex.Match(partHeaders, "(?im)^etag: *(\\S+)").Groups[1].Value;

    File.WriteAllText("complete.xml",
        $"<CompleteMultipartUpload><Part><PartNumber>1</PartNumber><ETag>{etag}</ETag></Part></CompleteMultipartUpload>");
    (int completeExitCode, _) = await CurlAsync([.. signing, "-sS", "-f", "-o", "complete.out", "--data-binary", "@complete.xml",
        $"{objectUrl}?uploadId={uploadId}"]);
    string outcome = completeExitCode == 0 ? "stored big.bin" : $"complete: curl exit {completeExitCode}";
    Console.WriteLine(outcome);
    return completeExitCode;
}

// What the server recorded: the object, if the upload completed.
async Task PrintWhatTheServerStoredAsync(string recordedServerId)
{
    CallToolResult stored = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = recordedServerId,
        ["path"] = "/photos/big.bin",
    });
    if (stored.IsError is true)
    {
        Console.WriteLine("server holds no big.bin");
        return;
    }

    string storedText = stored.StructuredContent!.Value.GetProperty("text").GetString()!.TrimEnd();
    Console.WriteLine($"server holds big.bin: {storedText}");
}

// start_server with these listen URL and arguments; the bucket is a folder in its in-memory store.
async Task<CallToolResult> StartAsync(string listenUrl, params string[] serverArguments)
{
    return await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { listenUrl },
        ["arguments"] = serverArguments,
        ["files"] = new Dictionary<string, string> { ["photos/readme.txt"] = "the bucket the app uploads to\n" },
    });
}

// The curl tool with these arguments: curl's exit code and standard output.
async Task<(int ExitCode, string Output)> CurlAsync(params string[] curlArguments)
{
    CallToolResult answer = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    JsonElement root = JsonDocument.Parse(answer.Content.OfType<TextContentBlock>().Single().Text).RootElement;
    int exitCode = root.GetProperty("exitCode").GetInt32();
    string output = root.GetProperty("standardOutput").GetProperty("content").GetString() ?? "";
    return (exitCode, output);
}

// The first Digest nonce a fresh server with seed 3 and an account sends.
async Task<string> FirstDigestNonceAsync()
{
    CallToolResult nonceServer = await StartAsync("http://127.0.0.1:0", "--random-seed", "3", "--user", "alice:s3cret");
    string boundUrl = nonceServer.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
    (_, string headers) = await CurlAsync("-s", "-o", "challenge.out", "-D", "-", boundUrl + "a.txt");
    return Regex.Match(headers, "nonce=\"([0-9a-f]+)\"").Groups[1].Value;
}
