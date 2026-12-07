// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent explains an S3 SignatureDoesNotMatch: surl-mcp runs the S3 server, curl-mcp's curl tool sends
// the client's request, and the agent reads the signed request from get_exchanges, signs it again with
// the account's secret under a few readings, and names the part the client signed differently.
// server.pem and server.key are in the folder.
// Run: dotnet run explain-signature.cs -- <case>
//   path     an app's own signer puts the bucket in the path it signs (virtual-hosted request)
//   secret   curl signs with a wrong secret
//   right    curl signs with the right secret
#:package ModelContextProtocol.Core@2.4.0

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string AccessKeyId = "AKIAIOSFODNN7EXAMPLE";
const string Secret = "s3cret";
const string BucketHost = "photos.s3.us-east-1.amazonaws.com";

string caseName = args.Length > 0 ? args[0] : "path";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string here = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", here);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", here);

// S3 over TLS, one key pair, and a bucket holding one object.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "s3://127.0.0.1:0" },
    ["arguments"] = new[] { "--cert", "server.pem", "--key", "server.key", "--user", $"{AccessKeyId}:{Secret}" },
    ["files"] = new Dictionary<string, string> { ["photos/hello.txt"] = "hello\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
int port = new Uri(startedServer.GetProperty("bound_urls")[0].GetString()!).Port;

// The client's request for photos/hello.txt.
string[] curlArguments = ClientRequest(caseName, port);
CallToolResult sent = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
using JsonDocument curlAnswer = JsonDocument.Parse(sent.Content.OfType<TextContentBlock>().Single().Text);
string curlOutput = curlAnswer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString()!;
string[] outputLines = curlOutput.Split('\n');
string responseBody = string.Join("\n", outputLines[..^1]);
string statusCode = outputLines[^1];
Console.WriteLine($"client: {statusCode} {ErrorCodeIn(responseBody)}".TrimEnd());

// The agent: wait for the exchange to end, then read the request as the server received it.
string received = await ReadReceivedRequestAsync(surl, serverId);
string[] headLines = received[..received.IndexOf("\r\n\r\n")].Split("\r\n");
string[] requestLine = headLines[0].Split(' ');
string method = requestLine[0];
string target = requestLine[1];
string path = target.Split('?')[0];
string query = target.Contains('?') ? target.Split('?')[1] : "";
Dictionary<string, string> headers = headLines
    .Skip(1)
    .Select(headerLine => headerLine.Split(':', 2))
    .ToDictionary(nameAndValue => nameAndValue[0].Trim().ToLowerInvariant(), nameAndValue => nameAndValue[1].Trim());

// The Authorization header names what the client signed: the scope, the signed headers and the signature.
string authorization = headers["authorization"];
string credential = authorization.Split("Credential=")[1].Split(',')[0];
string scope = credential.Split('/', 2)[1];
string[] signedHeaderNames = authorization.Split("SignedHeaders=")[1].Split(',')[0].Split(';');
string clientSignature = authorization.Split("Signature=")[1].Trim();
string scopeAfterDate = scope.Split('/', 2)[1];
Console.WriteLine($"signed: {method} {path}, scope {scopeAfterDate}, headers {string.Join(";", signedHeaderNames)}");

// Sign the request again with the account's secret: as it arrived, then under readings a client might have used.
string receivedPayloadHash = headers["x-amz-content-sha256"];
var readings = new (string Name, string Path, string PayloadHash)[]
{
    ("as received", path, receivedPayloadHash),
    ("with the bucket in the path", "/photos" + path, receivedPayloadHash),
    ("with UNSIGNED-PAYLOAD as the payload hash", path, "UNSIGNED-PAYLOAD"),
};
IEnumerable<(string Name, string Value)> signedHeaders = signedHeaderNames
    .Select(name => (name, headers[name]));
string? matchedReading = null;
foreach ((string readingName, string signedPath, string payloadHash) in readings)
{
    string signature = Sign(method, signedPath, query, signedHeaders, payloadHash, headers["x-amz-date"], scope, Secret);
    bool isMatch = signature == clientSignature;
    Console.WriteLine($"{readingName}: {(isMatch ? "matches" : "differs")}");
    if (isMatch && matchedReading is null)
    {
        matchedReading = readingName;
    }
}

Console.WriteLine(Diagnosis(matchedReading, path));
return 0;

static async Task<McpClient> StartHostAsync(string hostName, string rootVariable, string root)
{
    var transportOptions = new StdioClientTransportOptions
    {
        Name = hostName,
        Command = hostName,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = root },
    };
    return await McpClient.CreateAsync(new StdioClientTransport(transportOptions));
}

static string[] ClientRequest(string caseName, int port)
{
    string[] reachLocalServer = ["-s", "-S", "--cacert", "server.pem", "--connect-to", $"::127.0.0.1:{port}", "-w", "\n%{http_code}"];
    string objectUrl = $"https://{BucketHost}/hello.txt";
    return caseName switch
    {
        // An app's own signer, which signs /photos/hello.txt but sends the virtual-hosted /hello.txt.
        "path" => [.. reachLocalServer, .. AppSignerHeaders("/photos/hello.txt"), objectUrl],
        "secret" => [.. reachLocalServer, "-u", $"{AccessKeyId}:not-the-secret", "--aws-sigv4", "aws:amz:us-east-1:s3", objectUrl],
        _ => [.. reachLocalServer, "-u", $"{AccessKeyId}:{Secret}", "--aws-sigv4", "aws:amz:us-east-1:s3", objectUrl],
    };
}

// The S3 error code in a refusal's XML body, or "" when there is none.
static string ErrorCodeIn(string responseBody)
{
    if (!responseBody.Contains("<Code>"))
    {
        return "";
    }

    return responseBody.Split("<Code>")[1].Split("</Code>")[0];
}

static async Task<string> ReadReceivedRequestAsync(McpClient surl, string serverId)
{
    CallToolResult ended = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_ended" },
        ["timeout_ms"] = 10000,
    });
    long exchangeId = ended.StructuredContent!.Value.GetProperty("event").GetProperty("exchange_id").GetInt64();
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["after_exchange_id"] = exchangeId - 1,
        ["max_exchanges"] = 1,
    });
    IEnumerable<string?> receivedData = recorded.StructuredContent!.Value
        .GetProperty("exchanges")[0]
        .GetProperty("chunks")
        .EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
        .Select(chunk => chunk.GetProperty("data").GetString());
    return string.Concat(receivedData);
}

static string Diagnosis(string? matchedReading, string path)
{
    return matchedReading switch
    {
        "as received" => "diagnosis: the signature is right for the request as it arrived",
        null => "diagnosis: no reading reproduces the client's signature, which leaves the signing key: check the secret",
        _ => $"diagnosis: the client signed the request {matchedReading}: the canonical path it signed is not {path}, the path it sent",
    };
}

// The client side of the "path" case: an app's own SigV4 signer that signs the path-style path.
static string[] AppSignerHeaders(string signedPath)
{
    string date = DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmss'Z'");
    string emptyPayloadHash = Convert.ToHexStringLower(SHA256.HashData([]));
    string scope = $"{date[..8]}/us-east-1/s3/aws4_request";
    (string Name, string Value)[] signedHeaders = [("host", BucketHost), ("x-amz-content-sha256", emptyPayloadHash), ("x-amz-date", date)];
    string signature = Sign("GET", signedPath, "", signedHeaders, emptyPayloadHash, date, scope, Secret);
    string authorization = $"AWS4-HMAC-SHA256 Credential={AccessKeyId}/{scope}, SignedHeaders=host;x-amz-content-sha256;x-amz-date, Signature={signature}";
    return
    [
        "-H", $"x-amz-date: {date}",
        "-H", $"x-amz-content-sha256: {emptyPayloadHash}",
        "-H", $"Authorization: {authorization}",
    ];
}

// Signature Version 4: the canonical request, the string to sign, and the key derived from the secret.
static string Sign(string method, string path, string query, IEnumerable<(string Name, string Value)> headers, string payloadHash, string date, string scope, string secret)
{
    List<(string Name, string Value)> signedHeaders = headers.ToList();
    string canonicalHeaders = string.Concat(signedHeaders.Select(header => $"{header.Name}:{header.Value}\n"));
    string signedHeaderNames = string.Join(";", signedHeaders.Select(header => header.Name));
    string canonicalRequest = string.Join("\n", method, path, query, canonicalHeaders, signedHeaderNames, payloadHash);
    string canonicalRequestHash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(canonicalRequest)));
    string stringToSign = string.Join("\n", "AWS4-HMAC-SHA256", date, scope, canonicalRequestHash);
    byte[] signingKey = DeriveSigningKey(secret, scope);
    return Convert.ToHexStringLower(HMACSHA256.HashData(signingKey, Encoding.UTF8.GetBytes(stringToSign)));
}

static byte[] DeriveSigningKey(string secret, string scope)
{
    byte[] key = Encoding.UTF8.GetBytes("AWS4" + secret);
    foreach (string scopePart in scope.Split('/'))
    {
        key = HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(scopePart));
    }

    return key;
}
