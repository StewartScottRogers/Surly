// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts an HTTP server that accepts uploads from one account with surl-mcp, puts a file into it with
// curl-mcp and reads it back from the store with read_file, over the official MCP SDK.
// Run: dotnet run uploads.cs [-- replace|refused|uploads-off|no-account|anonymous|events|unstored|overwrite|plaintext]
//   (no argument) a Digest upload, and the file read back from the store
//   replace       upload the same path twice
//   refused       uploads that fail: a missing folder, no login, a wrong password, Basic
//   uploads-off   a server started without --allow-uploads
//   no-account    uploads on and no account
//   anonymous     uploads on and --allow-anonymous, no account
//   events        the store change the upload made
//   unstored      curl's exit code for refused uploads, Basic with a wrong password, and the paths read back
//   overwrite     upload, change the local file, upload again, read the store
//   plaintext     Basic uploads to a server started with --allow-plaintext-auth
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "upload";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();

// The file to upload is local, and curl -T reads it from the folder curl-mcp is confined to.
File.WriteAllText("notes.txt", "uploaded by curl\n");

await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

UploadServer server = await StartUploadServerAsync(surl, curl, scenario);

switch (scenario)
{
    case "replace":
        await UploadTwiceAsync(server);
        break;
    case "refused":
        await TryRefusedUploadsAsync(server);
        break;
    case "uploads-off":
        await PutAsync(server, "upload", AliceByDigest(), "notes.txt");
        break;
    case "no-account" or "anonymous":
        await UploadAndReadBackAsync(server, []);
        break;
    case "events":
        await UploadAndShowStoreChangesAsync(server);
        break;
    case "unstored":
        await ShowUnstoredUploadsAsync(server);
        break;
    case "overwrite":
        await UploadChangeAndUploadAgainAsync(server);
        break;
    case "plaintext":
        await UploadWithBasicAsync(server);
        break;
    default:
        await UploadAndReadBackAsync(server, AliceByDigest());
        break;
}

return 0;

static async Task<McpClient> StartHostAsync(string command, string rootVariable, string rootFolder)
{
    var transportOptions = new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = rootFolder },
    };
    return await McpClient.CreateAsync(new StdioClientTransport(transportOptions));
}

// surl-mcp: an HTTP server on a free port.
static async Task<UploadServer> StartUploadServerAsync(McpClient surl, McpClient curl, string scenario)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["arguments"] = SurlOptionsFor(scenario),
    });
    JsonElement answer = started.StructuredContent!.Value;
    string serverId = answer.GetProperty("server_id").GetString()!;
    string baseUrl = answer.GetProperty("bound_urls")[0].GetString()!;
    return new UploadServer(surl, curl, serverId, baseUrl);
}

// Each option is surl's own, passed in surl's own words; the refusal runs leave the uploads, or the account, out.
static List<string> SurlOptionsFor(string scenario)
{
    var surlOptions = new List<string>();
    bool shouldAllowUploads = scenario != "uploads-off";
    bool hasAccount = scenario is not ("no-account" or "anonymous");
    if (shouldAllowUploads)
    {
        surlOptions.Add("--allow-uploads");
    }

    if (hasAccount)
    {
        surlOptions.AddRange(["--user", "alice:s3cret"]);
    }

    if (scenario == "anonymous")
    {
        surlOptions.Add("--allow-anonymous");
    }

    if (scenario == "plaintext")
    {
        surlOptions.Add("--allow-plaintext-auth");
    }

    return surlOptions;
}

static string[] AliceByDigest() => ["--digest", "-u", "alice:s3cret"];

static async Task UploadTwiceAsync(UploadServer server)
{
    await PutAsync(server, "first", AliceByDigest(), "notes.txt");
    await PutAsync(server, "second", AliceByDigest(), "notes.txt");
}

static async Task TryRefusedUploadsAsync(UploadServer server)
{
    await PutAsync(server, "missing folder", AliceByDigest(), "nowhere/notes.txt");
    await PutAsync(server, "no login", [], "anon.txt");
    await PutAsync(server, "wrong password", ["--digest", "-u", "alice:wrong"], "w.txt");
    await PutAsync(server, "basic", ["-u", "alice:s3cret"], "b.txt");
    await ReadFileAsync(server, "/anon.txt");
}

static async Task UploadAndReadBackAsync(UploadServer server, string[] login)
{
    await PutAsync(server, "upload", login, "notes.txt");
    await ReadFileAsync(server, "/notes.txt");
}

static async Task UploadAndShowStoreChangesAsync(UploadServer server)
{
    await PutAsync(server, "upload", AliceByDigest(), "notes.txt");
    CallToolResult result = await server.Surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = server.ServerId,
        ["kinds"] = new[] { "store_changed" },
    });
    JsonElement events = result.StructuredContent!.Value.GetProperty("events");
    foreach (JsonElement storeChange in events.EnumerateArray())
    {
        Console.WriteLine($"store_changed: {storeChange.GetProperty("change")} {storeChange.GetProperty("name")}");
    }
}

static async Task ShowUnstoredUploadsAsync(UploadServer server)
{
    await PutAsync(server, "missing folder", AliceByDigest(), "nowhere/notes.txt", shouldShowExitCode: true);
    await PutAsync(server, "wrong password", ["--digest", "-u", "alice:wrong"], "w.txt", shouldShowExitCode: true);
    await PutAsync(server, "basic", ["-u", "alice:s3cret"], "b.txt", shouldShowExitCode: true);
    await PutAsync(server, "basic, wrong password", ["-u", "alice:wrong"], "bw.txt", shouldShowExitCode: true);
    await ReadFileAsync(server, "/nowhere/notes.txt");
    await ReadFileAsync(server, "/w.txt");
    await ReadFileAsync(server, "/b.txt");
}

static async Task UploadChangeAndUploadAgainAsync(UploadServer server)
{
    await PutAsync(server, "first", AliceByDigest(), "notes.txt");
    File.WriteAllText("notes.txt", "uploaded again\n");
    await PutAsync(server, "second", AliceByDigest(), "notes.txt");
    await ReadFileAsync(server, "/notes.txt");
}

static async Task UploadWithBasicAsync(UploadServer server)
{
    await PutAsync(server, "basic", ["-u", "alice:s3cret"], "notes.txt");
    await PutAsync(server, "basic, wrong password", ["-u", "alice:wrong"], "bw.txt");
    await ReadFileAsync(server, "/notes.txt");
}

// One curl-mcp call: curl -T, with the login options given, answering the status code curl wrote.
static async Task PutAsync(UploadServer server, string label, string[] login, string path, bool shouldShowExitCode = false)
{
    var curlArguments = new List<string> { "-s", "-o", "put.out", "-w", "%{http_code}" };
    curlArguments.AddRange(login);
    curlArguments.AddRange(["-T", "notes.txt", server.BaseUrl + path]);
    CallToolResult result = await server.Curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    string exitPart = shouldShowExitCode ? $"exit {answer.RootElement.GetProperty("exitCode")}, " : "";
    string? statusCode = answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString();
    Console.WriteLine($"{label}: {exitPart}{statusCode}");
}

// surl-mcp read_file: what the store holds at a path, or the error when it holds nothing.
static async Task ReadFileAsync(UploadServer server, string path)
{
    CallToolResult result = await server.Surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = server.ServerId,
        ["path"] = path,
    });
    if (result.IsError == true)
    {
        string reason = result.Content.OfType<TextContentBlock>().Single().Text;
        Console.WriteLine($"read_file {path}: error: {reason}");
        return;
    }

    JsonElement file = result.StructuredContent!.Value;
    string? contentType = file.GetProperty("content_type").GetString();
    string? text = file.GetProperty("text").GetString();
    Console.Write($"read_file {path}: {file.GetProperty("byte_count")} bytes, {contentType}, {text}");
}

record UploadServer(McpClient Surl, McpClient Curl, string ServerId, string BaseUrl);
