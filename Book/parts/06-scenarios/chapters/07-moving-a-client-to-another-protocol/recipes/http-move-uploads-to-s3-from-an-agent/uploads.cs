// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent moves an app's uploads from HTTP PUT to S3: surl-mcp serves one store over HTTPS and S3,
// curl-mcp uploads once each way, and the agent reads the store and the server's record back, over the
// official MCP SDK.
// Run: dotnet run uploads.cs [-- across|codes|refused|cutover]
//   (no argument) one upload each way, the bucket listed, the store and the record read back
//   across        each upload read back over the other protocol
//   codes         the status of a first upload and of a replacing one, over each protocol
//   refused       an HTTP PUT with no login, an unsigned S3 put, and one signed with the wrong secret
//   cutover       a server that takes signed requests only
// server.pem and server.key come from setup: in recipe.yml; report.csv and summary.csv are fixtures.
#:package ModelContextProtocol.Core@2.4.0

using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string KeyPairLogin = "AKIAIOSFODNN7EXAMPLE:s3cret";
const string WrongSecretLogin = "AKIAIOSFODNN7EXAMPLE:wrong";
const string WriteStatusCode = "%{http_code}";

string scenario = args.Length > 0 ? args[0] : "move";
bool isSignedOnly = scenario == "cutover";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl-mcp: one store, an s3:// listener for the new client and an https:// one for the old, one key pair
// for both, uploads on, in surl's own words. "cutover" adds --auth aws-sigv4: signed requests only.
var surlArguments = new List<string>
{
    "--cert", "server.pem", "--key", "server.key", "--user", KeyPairLogin, "--allow-uploads", "--list-directories",
};
if (isSignedOnly)
{
    surlArguments.AddRange(["--auth", "aws-sigv4"]);
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "s3://127.0.0.1:0", "https://127.0.0.1:0" },
    ["arguments"] = surlArguments,
    ["files"] = new Dictionary<string, string> { ["uploads/readme.txt"] = "uploads land here\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string[] boundUrls = startedServer
    .GetProperty("bound_urls")
    .EnumerateArray()
    .Select(url => url.GetString()!)
    .ToArray();
string s3Port = new Uri(boundUrls[0]).Port.ToString();
string httpsRoot = boundUrls[1];

switch (scenario)
{
    case "move":
        await UploadOnceEachWayAsync();
        break;
    case "across":
        await ReadEachUploadOverTheOtherProtocolAsync();
        break;
    case "codes":
        Console.WriteLine($"HTTP PUT, new: {await UploadWithOldClientAsync("report.csv", httpsRoot + "uploads/again.csv")}");
        Console.WriteLine($"HTTP PUT, replacing: {await UploadWithOldClientAsync("report.csv", httpsRoot + "uploads/again.csv")}");
        Console.WriteLine($"S3 put, new: {await UploadWithNewClientAsync("summary.csv", "s3://uploads/twice.csv")}");
        Console.WriteLine($"S3 put, replacing: {await UploadWithNewClientAsync("summary.csv", "s3://uploads/twice.csv")}");
        break;
    case "refused":
        await TryUploadsTheServerRefusesAsync();
        break;
    case "cutover":
        Console.WriteLine($"old client, HTTP PUT report.csv: {await UploadWithOldClientAsync("report.csv", httpsRoot + "uploads/report.csv")}");
        Console.WriteLine($"store: report.csv {await CompareStoredAsync("report.csv", "report.csv")}");
        Console.WriteLine($"new client, S3 put report.csv: {await UploadWithNewClientAsync("report.csv", "s3://uploads/report.csv")}");
        Console.WriteLine($"store: report.csv {await CompareStoredAsync("report.csv", "report.csv")}");
        break;
}

return 0;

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

// One upload each way, the bucket listed, then the store and the server's judged logins.
async Task UploadOnceEachWayAsync()
{
    Console.WriteLine($"old client, HTTP PUT report.csv: {await UploadWithOldClientAsync("report.csv", httpsRoot + "uploads/report.csv")}");
    Console.WriteLine($"new client, S3 put summary.csv: {await UploadWithNewClientAsync("summary.csv", "s3://uploads/summary.csv")}");
    CurlRun bucketListing = await RunNewClientAsync("s3://uploads/");
    Console.Write(bucketListing.StandardOutput);

    Console.WriteLine($"store: {string.Join(", ", await ListStoredNamesAsync())}");
    string reportStored = await CompareStoredAsync("report.csv", "report.csv");
    string summaryStored = await CompareStoredAsync("summary.csv", "summary.csv");
    Console.WriteLine($"store: report.csv {reportStored}, summary.csv {summaryStored}");

    JsonElement loginEvents = await CallToolAsync(surl, "get_events", new()
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
    });
    foreach (JsonElement login in loginEvents.GetProperty("events").EnumerateArray())
    {
        string scheme = login.GetProperty("scheme").GetString()!;
        string mechanism = login.GetProperty("mechanism").GetString()!;
        string account = login.GetProperty("account").GetString()!;
        Console.WriteLine($"login judged: {scheme} {mechanism} {account}");
    }
}

async Task ReadEachUploadOverTheOtherProtocolAsync()
{
    await RunOldClientAsync("-T", "report.csv", httpsRoot + "uploads/report.csv");
    await RunNewClientAsync("-T", "summary.csv", "s3://uploads/summary.csv");
    string reportOverS3 = (await RunNewClientAsync("s3://uploads/report.csv")).StandardOutput;
    string summaryOverHttps = (await RunOldClientAsync(httpsRoot + "uploads/summary.csv")).StandardOutput;

    bool isReportIdentical = reportOverS3 == File.ReadAllText("report.csv");
    bool isSummaryIdentical = summaryOverHttps == File.ReadAllText("summary.csv");
    Console.WriteLine($"HTTP upload read over S3: {(isReportIdentical ? "identical" : "DIFFERENT")}");
    Console.WriteLine($"S3 upload read over HTTPS: {(isSummaryIdentical ? "identical" : "DIFFERENT")}");
}

// An HTTP PUT with no login, an S3 put with no signature, and one signed with the wrong secret.
async Task TryUploadsTheServerRefusesAsync()
{
    CurlRun noLogin = await RunCurlAsync("-s", "--cacert", "server.pem", "-T", "report.csv", "-w", WriteStatusCode, httpsRoot + "uploads/nobody.csv");
    Console.WriteLine($"HTTP PUT, no login: {noLogin.StandardOutput}");

    string[] toS3Port = ["--connect-to", $"::127.0.0.1:{s3Port}"];
    CurlRun unsigned = await RunCurlAsync(["-sS", "--cacert", "server.pem", .. toS3Port, "-T", "summary.csv", "s3://uploads/nobody.csv"]);
    Console.WriteLine($"S3 put, unsigned: exit {unsigned.ExitCode}, {unsigned.StandardError.Trim()}");

    CurlRun wrongSecret = await RunCurlAsync(["-sS", "--cacert", "server.pem", .. toS3Port, "-u", WrongSecretLogin, "-T", "summary.csv", "s3://uploads/nobody.csv"]);
    Console.WriteLine($"S3 put, wrong secret: exit {wrongSecret.ExitCode}, {wrongSecret.StandardError.Trim()}");

    Console.WriteLine($"store: nobody.csv {await CompareStoredAsync("nobody.csv", "report.csv")}");
}

// One tool call; the structured answer, or the text answer parsed as JSON (curl-mcp answers in text).
static async Task<JsonElement> CallToolAsync(McpClient host, string tool, Dictionary<string, object?> arguments)
{
    CallToolResult result = await host.CallToolAsync(tool, arguments);
    if (result.StructuredContent is JsonElement structured)
    {
        return structured;
    }

    string answerText = result.Content.OfType<TextContentBlock>().First().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

// One curl-mcp call: the exit code, standard output and standard error.
async Task<CurlRun> RunCurlAsync(params string[] curlArguments)
{
    JsonElement answer = await CallToolAsync(curl, "curl", new() { ["args"] = curlArguments });
    return new CurlRun(
        answer.GetProperty("exitCode").GetInt32(),
        answer.GetProperty("standardOutput").GetProperty("content").GetString()!,
        answer.GetProperty("standardError").GetProperty("content").GetString()!);
}

// The old client: HTTPS with the key pair as user and password, Basic over TLS.
Task<CurlRun> RunOldClientAsync(params string[] rest) =>
    RunCurlAsync(["-s", "--cacert", "server.pem", "-u", KeyPairLogin, .. rest]);

// The new client: an s3:// URL signed with the key pair, sent to the server's s3 port.
Task<CurlRun> RunNewClientAsync(params string[] rest) =>
    RunCurlAsync(["-s", "--cacert", "server.pem", "--connect-to", $"::127.0.0.1:{s3Port}", "-u", KeyPairLogin, .. rest]);

// An upload's status code, as curl -w writes it.
async Task<string> UploadWithOldClientAsync(string localFile, string url) =>
    (await RunOldClientAsync("-T", localFile, "-w", WriteStatusCode, url)).StandardOutput;

async Task<string> UploadWithNewClientAsync(string localFile, string url) =>
    (await RunNewClientAsync("-T", localFile, "-w", WriteStatusCode, url)).StandardOutput;

// The names surl-mcp's list_files finds in the bucket's folder.
async Task<IEnumerable<string>> ListStoredNamesAsync()
{
    JsonElement listing = await CallToolAsync(surl, "list_files", new() { ["server_id"] = serverId, ["path"] = "/uploads" });
    return listing
        .GetProperty("entries")
        .EnumerateArray()
        .Select(entry => entry.GetProperty("name").GetString()!);
}

// What the store holds under /uploads, read with read_file, against a local file: the same, other, or nothing.
async Task<string> CompareStoredAsync(string name, string localFile)
{
    CallToolResult result = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = $"/uploads/{name}",
    });
    if (result.IsError == true)
    {
        return "absent";
    }

    string stored = result.StructuredContent!.Value.GetProperty("text").GetString()!;
    bool isIdentical = stored == File.ReadAllText(localFile);
    return isIdentical ? "identical" : "DIFFERENT";
}

// What one curl run left: its exit code, standard output and standard error.
record CurlRun(int ExitCode, string StandardOutput, string StandardError);
