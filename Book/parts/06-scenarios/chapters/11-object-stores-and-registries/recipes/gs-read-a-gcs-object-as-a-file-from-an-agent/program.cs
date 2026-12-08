// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent checks that objects written through Cloud Storage can be read as files: surl-mcp serves one store
// as gs:// and https://, curl-mcp writes through gs:// and reads over https://, and read_file shows the stored
// file. server.pem, server.key, note.txt, report.txt and tail.txt are in the folder.
// Run: dotnet run program.cs [-- <case>]
//   write-and-read (default)  put an object through gs://, read it over https://, read the stored file
//   no-trailing-newline       an object whose last byte is not a newline
//   nested-name               an object name with slashes
//   file-is-an-object         an object that was already in the store, read through gs://
//   put-with-the-token        a put with the OAuth token, read with the HMAC key pair over https://
//   content-type              the Content-Type of an object read over https://
//   https-needs-a-login       a read over https:// with no login
//   wrong-secret              a put signed with the wrong secret
//   refused-is-not-written    the same refused put, then a read of the name
//   missing-object            a get of a name that holds nothing
//   uploads-off               a put to a server without --allow-uploads
//   uploads-off-reads         reads from that server
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "write-and-read";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string thisFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

JsonElement server = await StartTheStoreAsync();
string serverId = server.GetProperty("server_id").GetString()!;
// bound_urls has one address per listen URL, in order: gs:// first, https:// second.
JsonElement boundUrls = server.GetProperty("bound_urls");
int gsPort = new Uri(boundUrls[0].GetString()!).Port;
int httpsPort = new Uri(boundUrls[1].GetString()!).Port;
string https = $"https://127.0.0.1:{httpsPort}";

// The two ways to log in, and where gs:// goes: Google's host name, routed to the server.
string[] hmacKey = ["-u", "GOOGTESTKEY:s3cret"];
string[] wrongSecret = ["-u", "GOOGTESTKEY:wrong"];
string[] oauthToken = ["--oauth2-bearer", "ya29.t0ken"];
string[] routeToTheServer = ["--cacert", "server.pem", "--connect-to", $"::127.0.0.1:{gsPort}"];
string[] trustTheServerCertificate = ["--cacert", "server.pem"];

switch (scenario)
{
    case "no-trailing-newline":
        await CompareAnObjectWithoutATrailingNewlineAsync();
        break;
    case "nested-name":
        await ReadANestedNameAsync();
        break;
    case "file-is-an-object":
        CurlCall seed = await CurlAsync(["-sS", .. routeToTheServer, .. hmacKey, "gs://photos/seed.txt"]);
        Console.WriteLine($"get: {Describe(seed)}");
        break;
    case "put-with-the-token":
        await PutWithTheTokenAndReadWithTheKeyAsync();
        break;
    case "content-type":
        CurlCall typed = await CurlAsync(["-sS", .. trustTheServerCertificate, .. oauthToken, "-o", "seed.out", "-w", "%{content_type}", $"{https}/photos/seed.txt"]);
        Console.WriteLine($"Content-Type: {typed.Text}");
        break;
    case "https-needs-a-login":
        CurlCall withoutLogin = await CurlAsync(["-sS", .. trustTheServerCertificate, "-o", "none.out", "-w", "%{http_code}", $"{https}/photos/seed.txt"]);
        Console.WriteLine($"read with no login: {withoutLogin.Text}");
        break;
    case "wrong-secret":
        CurlCall refused = await CurlAsync(["-sS", .. routeToTheServer, .. wrongSecret, "-T", "note.txt", "gs://photos/refused.txt"]);
        Console.WriteLine($"put: {Describe(refused)}");
        break;
    case "refused-is-not-written":
        await ShowThatARefusedPutWritesNothingAsync();
        break;
    case "missing-object":
        CurlCall missing = await CurlAsync(["-sS", .. routeToTheServer, .. hmacKey, "gs://photos/missing.txt"]);
        Console.WriteLine($"get: {Describe(missing)}");
        break;
    case "uploads-off":
        CurlCall put = await CurlAsync(["-sS", .. routeToTheServer, .. hmacKey, "-T", "note.txt", "gs://photos/note.txt"]);
        Console.WriteLine($"put: {Describe(put)}");
        break;
    case "uploads-off-reads":
        await ReadWithUploadsOffAsync();
        break;
    default:
        await WriteThroughCloudStorageAndReadOverHttpsAsync();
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

// surl-mcp: one store in memory served as Cloud Storage and as HTTPS, with an HMAC key pair and an OAuth token.
async Task<JsonElement> StartTheStoreAsync()
{
    bool areUploadsOff = scenario.StartsWith("uploads-off");
    var serverArguments = new List<string>
    {
        "--cert", "server.pem",
        "--key", "server.key",
        "--user", "GOOGTESTKEY:s3cret",
        "--user", ":ya29.t0ken",
    };
    if (!areUploadsOff)
    {
        serverArguments.Add("--allow-uploads");
    }

    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "gs://127.0.0.1:0", "https://127.0.0.1:0" },
        ["arguments"] = serverArguments,
        ["files"] = new Dictionary<string, string> { ["photos/seed.txt"] = "already here\n" },
    });
    return started.StructuredContent!.Value;
}

// One curl-mcp call with two transfers: the write through gs:// with the HMAC key pair, the read over
// https:// with the token. --next gives the second its own options.
async Task WriteThroughCloudStorageAndReadOverHttpsAsync()
{
    CurlCall both = await CurlAsync([
        "-sS", .. routeToTheServer, .. hmacKey, "-T", "note.txt", "gs://photos/note.txt",
        "--next",
        "-sS", .. trustTheServerCertificate, .. oauthToken, $"{https}/photos/note.txt",
    ]);
    Console.WriteLine($"put and read: exit {both.Exit}");
    Console.WriteLine($"read: {both.Text}");
    Console.WriteLine($"stored: {await StoredTextAsync("/photos/note.txt")}");
}

// -o keeps the bytes in a file, so what curl wrote can be compared; -w reports how many arrived.
async Task CompareAnObjectWithoutATrailingNewlineAsync()
{
    await CurlAsync(["-sS", .. routeToTheServer, .. hmacKey, "-T", "tail.txt", "gs://photos/tail.txt"]);
    CurlCall read = await CurlAsync(["-sS", .. trustTheServerCertificate, .. oauthToken, "-o", "got.txt", "-w", "%{size_download}", $"{https}/photos/tail.txt"]);
    byte[] received = File.ReadAllBytes("got.txt");
    byte[] uploaded = File.ReadAllBytes("tail.txt");
    bool isIdenticalToTheUpload = received.AsSpan().SequenceEqual(uploaded);
    Console.WriteLine($"read {read.Text} bytes, identical to the upload: {isIdenticalToTheUpload}");
}

async Task ReadANestedNameAsync()
{
    await CurlAsync(["-sS", .. routeToTheServer, .. hmacKey, "-T", "report.txt", "gs://photos/2026/q1/report.txt"]);
    CurlCall read = await CurlAsync(["-sS", .. trustTheServerCertificate, .. oauthToken, $"{https}/photos/2026/q1/report.txt"]);
    Console.WriteLine($"read: {read.Text}");
    Console.WriteLine($"stored at /photos/2026/q1/report.txt: {await StoredTextAsync("/photos/2026/q1/report.txt")}");
}

async Task PutWithTheTokenAndReadWithTheKeyAsync()
{
    CurlCall put = await CurlAsync(["-sS", .. routeToTheServer, .. oauthToken, "-T", "note.txt", "gs://photos/by-token.txt"]);
    Console.WriteLine($"put: {Describe(put)}");
    CurlCall read = await CurlAsync(["-sS", .. trustTheServerCertificate, .. hmacKey, $"{https}/photos/by-token.txt"]);
    Console.WriteLine($"read: {Describe(read)}");
}

async Task ShowThatARefusedPutWritesNothingAsync()
{
    CurlCall put = await CurlAsync(["-sS", .. routeToTheServer, .. wrongSecret, "-T", "note.txt", "gs://photos/refused.txt"]);
    Console.WriteLine($"put: {Describe(put)}");
    CurlCall read = await CurlAsync(["-sS", .. trustTheServerCertificate, .. oauthToken, "-o", "none.out", "-w", "%{http_code}", $"{https}/photos/refused.txt"]);
    Console.WriteLine($"read over https: {read.Text}");
    Console.WriteLine($"store: {await StoredTextAsync("/photos/refused.txt")}");
}

async Task ReadWithUploadsOffAsync()
{
    CurlCall overCloudStorage = await CurlAsync(["-sS", .. routeToTheServer, .. hmacKey, "gs://photos/seed.txt"]);
    Console.WriteLine($"gs get: {Describe(overCloudStorage)}");
    CurlCall overHttps = await CurlAsync(["-sS", .. trustTheServerCertificate, .. hmacKey, $"{https}/photos/seed.txt"]);
    Console.WriteLine($"https get: {Describe(overHttps)}");
}

// One curl-mcp call: curl's exit code, whether the tool called it an error, and what it wrote. On success the
// text is standard output; a refusal is a tool error whose text is curl's own message.
async Task<CurlCall> CurlAsync(IEnumerable<string> curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = curlArguments.ToList(),
    });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    int exitCode = answer.RootElement.GetProperty("exitCode").GetInt32();
    string streamName = exitCode == 0 ? "standardOutput" : "standardError";
    string streamText = answer.RootElement.GetProperty(streamName).GetProperty("content").GetString() ?? "";
    bool isToolError = result.IsError == true;
    return new CurlCall(exitCode, isToolError, streamText.Replace("\r", "").Trim());
}

// A line for a call: the body, or for a refusal the exit code and the status and error code from curl's message.
string Describe(CurlCall call)
{
    if (call.Exit == 0)
    {
        return call.Text.Length > 0 ? call.Text : "done";
    }

    Match refusal = Regex.Match(call.Text, @"\(\d+\) Cloud Storage returned error (\d+): (\w+)");
    string toolError = call.IsToolError ? "yes" : "no";
    string status = refusal.Groups[1].Value;
    string errorCode = refusal.Groups[2].Value;
    return $"exit {call.Exit}, tool error: {toolError}, {status} {errorCode}";
}

// What surl-mcp's read_file says of a stored object: its text, or that it is not there.
async Task<string> StoredTextAsync(string path)
{
    CallToolResult read = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = path,
    });
    if (read.IsError == true)
    {
        return "no such object";
    }

    return read.StructuredContent!.Value.GetProperty("text").GetString()!.TrimEnd();
}

record CurlCall(int Exit, bool IsToolError, string Text);
