// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tests an S3 client's signing: put, list and delete with one key pair through curl-mcp, the
// same steps with a wrong secret, then what surl-mcp recorded. server.pem and server.key are in the folder.
// Run: dotnet run program.cs -- <case>
//   run         the wrong secret first, then the right one, then the store and the judged logins (the default)
//   read-only   the right secret against a server with uploads off
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string testCase = args.Length > 0 ? args[0] : "run";
bool isReadOnly = testCase == "read-only";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl-mcp: one key pair, listings on, uploads on unless read-only, last quarter's report in the bucket.
var serverArguments = new List<string> { "--cert", "server.pem", "--key", "server.key", "--user", "AKIAIOSFODNN7EXAMPLE:s3cret", "--list-directories" };
if (!isReadOnly)
{
    serverArguments.Add("--allow-uploads");
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "s3://127.0.0.1:0" },
    ["arguments"] = serverArguments,
    ["files"] = new Dictionary<string, string> { ["reports/2026-q2.csv"] = "region,total\nnorth,1100\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
int serverPort = new Uri(startedServer.GetProperty("bound_urls")[0].GetString()!).Port;

// The run: put this quarter's report and list, delete last quarter's, list again.
string[] secretsToTry = isReadOnly ? ["s3cret"] : ["wrong", "s3cret"];
foreach (string secret in secretsToTry)
{
    await RunTheStepsAsync(secret);
}

await PrintTheStoreAsync();
await PrintJudgedLoginsAsync();
return 0;

async Task RunTheStepsAsync(string secret)
{
    Console.WriteLine($"-- secret {secret}");
    string login = $"AKIAIOSFODNN7EXAMPLE:{secret}";
    await CurlAsync("put, list", ["-u", login, "-T", "q3.csv", "s3://reports/2026-q3.csv", "s3://reports/"]);
    await CurlAsync("delete", ["--aws-sigv4", "aws:amz:us-east-1:s3", "-u", login, "-X", "DELETE", "-w", "%{http_code}",
        "https://reports.s3.us-east-1.amazonaws.com/2026-q2.csv"]);
    await CurlAsync("list", ["-u", login, "s3://reports/"]);
}

// surl-mcp: what the server holds.
async Task PrintTheStoreAsync()
{
    CallToolResult listed = await surl.CallToolAsync("list_files", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/reports",
    });
    IEnumerable<string?> objectNames = listed.StructuredContent!.Value
        .GetProperty("entries")
        .EnumerateArray()
        .Select(entry => entry.GetProperty("name").GetString());
    Console.WriteLine($"list_files: {string.Join(", ", objectNames)}");
}

// surl-mcp: each login the server judged, in order.
async Task PrintJudgedLoginsAsync()
{
    CallToolResult recorded = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
    });
    JsonElement loginEvents = recorded.StructuredContent!.Value.GetProperty("events");
    IEnumerable<string> verdicts = loginEvents
        .EnumerateArray()
        .Select(login => login.GetProperty("is_accepted").GetBoolean() ? "accepted" : "refused");
    JsonElement account = loginEvents[0].GetProperty("account");
    Console.WriteLine($"login_judged ({account}): {string.Join(" ", verdicts)}");
}

// One curl-mcp call. --connect-to sends every bucket host to the server; --cacert trusts its certificate.
// The answer is text holding JSON; the program prints the exit code, the output on one line, and an S3 code.
async Task CurlAsync(string label, List<string> stepArguments)
{
    List<string> curlArguments = ["-sS", "--cacert", "server.pem", "--connect-to", $"::127.0.0.1:{serverPort}", .. stepArguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    JsonElement curlResult = answer.RootElement;
    string output = curlResult.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string errors = curlResult.GetProperty("standardError").GetProperty("content").GetString()!;
    string s3Code = FindS3ErrorCode(output + errors);
    string outputOnOneLine = WithoutErrorDocument(output)
        .Replace("\r", "")
        .Trim()
        .Replace("\n", " ");
    Console.WriteLine($"{label}: exitCode {curlResult.GetProperty("exitCode")} [{outputOnOneLine}]{s3Code}");
}

// The S3 code, from an error document or from curl's message, with a leading space; or nothing.
string FindS3ErrorCode(string text)
{
    Match code = Regex.Match(text, "<Code>(\\w+)</Code>|S3 returned error \\d+: (\\w+)");
    if (!code.Success)
    {
        return "";
    }

    return " " + code.Groups[1].Value + code.Groups[2].Value;
}

string WithoutErrorDocument(string output)
{
    return Regex.Replace(output, "<\\?xml.*</Error>", "", RegexOptions.Singleline);
}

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
