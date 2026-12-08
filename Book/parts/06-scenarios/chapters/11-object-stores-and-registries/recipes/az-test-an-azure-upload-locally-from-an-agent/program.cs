// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tests an Azure blob upload against a local stand-in: surl-mcp serves az as plain HTTP with a Bearer
// token, curl-mcp puts and gets blobs over http:// as an Azure client would, and read_file shows what was stored.
// Run: dotnet run program.cs [-- <case>]
//   put (default)  put a blob, then read the stored file with read_file
//   get-back       put a blob, then get it back
//   md5            compare the put answer's Content-MD5 with the upload's own hash
//   listed         list the container after a put
//   no-token, wrong-token, version-header, blob-type-header, missing-blob   refusals
//   uploads-off, uploads-off-reads   a server with uploads off: a put, then a get
//   plaintext-auth   a server without --allow-plaintext-auth
//   no-certificate   a server without --az-plaintext
#:package ModelContextProtocol.Core@2.4.0

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "put";
string noteContents = "uploaded over az\n";
const string BlobPath = "/photos/note.txt";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string thisFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

CallToolResult started = await StartTheStandInAsync();
if (started.IsError == true)
{
    // A refused start carries surl's own exit code and message.
    JsonElement refusal = started.StructuredContent!.Value;
    string firstLine = started.Content.OfType<TextContentBlock>().Single().Text.Split('\n')[0];
    Console.WriteLine($"start refused: exit {refusal.GetProperty("exit_code")}, {firstLine}");
    return 0;
}

JsonElement startAnswer = started.StructuredContent!.Value;
string serverId = startAnswer.GetProperty("server_id").GetString()!;
// bound_urls says az://127.0.0.1:port/; the plain-HTTP endpoint is the same address under http://.
var boundUrl = new Uri(startAnswer.GetProperty("bound_urls")[0].GetString()!);
string endpoint = $"http://127.0.0.1:{boundUrl.Port}";
string token = scenario == "wrong-token" ? "t0ken-xyz" : "t0ken-abc";

switch (scenario)
{
    case "get-back":
        await GetTheBlobBackAsync();
        break;
    case "md5":
        await CompareTheContentHashAsync();
        break;
    case "listed":
        await ListTheContainerAsync();
        break;
    case "missing-blob":
        await GetAMissingBlobAsync();
        break;
    case "uploads-off-reads":
        await GetTheSeededBlobAsync();
        break;
    default:
        // put, and every refusal of a put.
        await PutTheBlobAsync();
        break;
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

// surl-mcp: the stand-in. One Bearer token (an account with an empty name), uploads and listings on.
async Task<CallToolResult> StartTheStandInAsync()
{
    bool areUploadsOff = scenario is "uploads-off" or "uploads-off-reads";
    var serverArguments = new List<string> { "--user", ":t0ken-abc", "--list-directories" };
    if (scenario != "no-certificate")
    {
        serverArguments.Add("--az-plaintext");
    }

    if (scenario != "plaintext-auth")
    {
        serverArguments.Add("--allow-plaintext-auth");
    }

    if (!areUploadsOff)
    {
        serverArguments.Add("--allow-uploads");
    }

    return await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "az://127.0.0.1:0" },
        ["arguments"] = serverArguments,
        ["files"] = new Dictionary<string, string> { ["photos/seed.txt"] = "already here\n" },
    });
}

async Task GetTheBlobBackAsync()
{
    await SendAsync("PUT", BlobPath, noteContents);
    JsonElement answer = await SendAsync("GET", BlobPath);
    Console.WriteLine($"get: {answer.GetProperty("statusCode")} {BodyText(answer).TrimEnd()}");
}

async Task CompareTheContentHashAsync()
{
    JsonElement answer = await SendAsync("PUT", BlobPath, noteContents);
    string contentHash = HeaderValue(answer, "Content-MD5");
    string ownHash = Convert.ToBase64String(MD5.HashData(Encoding.UTF8.GetBytes(noteContents)));
    Console.WriteLine($"put: {answer.GetProperty("statusCode")}");
    Console.WriteLine($"Content-MD5: {contentHash}");
    Console.WriteLine($"the upload's own hash agrees: {contentHash == ownHash}");
}

async Task ListTheContainerAsync()
{
    await SendAsync("PUT", BlobPath, noteContents);
    JsonElement listing = await SendAsync("GET", "/photos?restype=container&comp=list");
    string listingXml = BodyText(listing);
    Console.WriteLine($"list: {listing.GetProperty("statusCode")}");
    foreach (string blobName in new[] { "note.txt", "seed.txt" })
    {
        bool isListed = listingXml.Contains($"<Name>{blobName}</Name>");
        Console.WriteLine($"{blobName} listed: {isListed}");
    }
}

async Task GetAMissingBlobAsync()
{
    JsonElement answer = await SendAsync("GET", "/photos/other.txt");
    Console.WriteLine($"get: {answer.GetProperty("statusCode")} {HeaderValue(answer, "x-ms-error-code")}");
}

async Task GetTheSeededBlobAsync()
{
    JsonElement answer = await SendAsync("GET", "/photos/seed.txt");
    Console.WriteLine($"get: {answer.GetProperty("statusCode")} {BodyText(answer).TrimEnd()}");
}

async Task PutTheBlobAsync()
{
    JsonElement answer = await SendAsync("PUT", BlobPath, noteContents);
    string errorCode = HeaderValue(answer, "x-ms-error-code");
    string errorSuffix = errorCode.Length > 0 ? $" {errorCode}" : "";
    Console.WriteLine($"put: {answer.GetProperty("statusCode")}{errorSuffix}");
    if (scenario != "put")
    {
        return;
    }

    // The agent reads what the stand-in stored with surl-mcp's read_file, with no HTTP in between.
    CallToolResult read = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = BlobPath,
    });
    string storedText = read.StructuredContent!.Value.GetProperty("text").GetString()!;
    bool isIdenticalToTheUpload = storedText == noteContents;
    Console.WriteLine($"stored {storedText.Length} bytes, identical to the upload: {isIdenticalToTheUpload}");
}

// One request as an Azure client sends it: the REST version, the blob type for a put, the Bearer token.
// A refusal scenario leaves out the one header it names.
// curl-mcp's transfer answers in text, as JSON; a refusal is an answer, not a tool error.
async Task<JsonElement> SendAsync(string method, string path, string? upload = null)
{
    bool isPut = upload is not null;
    var headers = new JsonArray();
    if (scenario != "version-header")
    {
        headers.Add(RequestHeader("x-ms-version", "2023-11-03"));
    }

    if (isPut && scenario != "blob-type-header")
    {
        headers.Add(RequestHeader("x-ms-blob-type", "BlockBlob"));
    }

    if (scenario != "no-token")
    {
        headers.Add(RequestHeader("Authorization", $"Bearer {token}"));
    }

    var request = new Dictionary<string, object?>
    {
        ["url"] = endpoint + path,
        ["method"] = method,
        ["headers"] = headers,
    };
    if (isPut)
    {
        request["body"] = new JsonObject { ["content"] = upload, ["isBase64"] = false };
    }

    CallToolResult result = await curl.CallToolAsync("transfer", request);
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}

JsonObject RequestHeader(string name, string value) => new() { ["name"] = name, ["value"] = value };

string BodyText(JsonElement answer) => answer.GetProperty("body").GetProperty("content").GetString()!;

// The value of a response header, whatever its case, or an empty string.
string HeaderValue(JsonElement answer, string name)
{
    JsonElement header = answer.GetProperty("headers")
        .EnumerateArray()
        .FirstOrDefault(h => string.Equals(h.GetProperty("name").GetString(), name, StringComparison.OrdinalIgnoreCase));
    return header is { ValueKind: JsonValueKind.Object } ? header.GetProperty("value").GetString()! : "";
}
