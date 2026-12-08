// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs a server that cuts every transfer after 4,000,000 bytes through surl-mcp, downloads a
// large file with curl-mcp, gets cut off, and resumes.
// Run: dotnet run cut-download.cs -- <case>
//   resume   download with the curl tool, get cut off, resume with -C - (the default)
//   restart  the curl tool retrying from the start, as a client that does not resume would
//   short    transfer of a short file through the same rule
#:package ModelContextProtocol.Core@2.4.0

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "resume";

// big.txt, in a folder the server will serve: 5,000,000 random hexadecimal digits and a line end.
string workingFolder = Directory.GetCurrentDirectory();
Directory.CreateDirectory("site");
Directory.CreateDirectory("dl");
string randomDigits = Convert.ToHexString(RandomNumberGenerator.GetBytes(2_500_000));
byte[] bigFile = Encoding.ASCII.GetBytes(randomDigits + "\n");
File.WriteAllBytes(Path.Combine("site", "big.txt"), bigFile);
File.WriteAllText(Path.Combine("site", "hello.txt"), "hello from surl\n");
string downloadPath = Path.Combine("dl", "big.txt");
File.Delete(downloadPath);

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The server serves site/ and drops every connection once it has sent 4,000,000 bytes on it.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["arguments"] = new[] { "--directory", "site", "--fault", "drop;after-bytes=4000000" },
});
JsonElement server = started.StructuredContent!.Value;
string serverId = server.GetProperty("server_id").GetString()!;
string serverUrl = server.GetProperty("bound_urls")[0].GetString()!;

if (scenario == "short")
{
    await TransferTheShortFileAsync();
    return 0;
}

if (scenario == "restart")
{
    await RunCurlAsync("restarting", "-sS", "--max-time", "30", "--retry", "2", "--retry-all-errors", "--retry-delay", "1",
        "-o", "dl/again.txt", "-w", "%{num_retries} retries", serverUrl + "big.txt");
    return 0;
}

int firstExitCode = await RunCurlAsync("from the start", "-sS", "--max-time", "30", "-o", "dl/big.txt",
    "-w", "%{http_code} %{size_download}", serverUrl + "big.txt");
bool wasCutOff = firstExitCode != 0;
if (wasCutOff)
{
    Console.WriteLine($"partial file: {new FileInfo(downloadPath).Length} bytes");
    await RunCurlAsync("resumed", "-sS", "--max-time", "30", "-C", "-", "-o", "dl/big.txt", "-w", "%{http_code}", serverUrl + "big.txt");
}

bool isWholeFile = File.ReadAllBytes(downloadPath).AsSpan().SequenceEqual(bigFile);
Console.WriteLine($"whole file: {(isWholeFile ? "yes" : "no")}");
await PrintAppliedFaultsAsync();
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

async Task TransferTheShortFileAsync()
{
    CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?>
    {
        ["url"] = serverUrl + "hello.txt",
        ["timeoutSeconds"] = 30,
    });
    JsonElement answer = ParseAnswer(fetched);
    JsonElement statusCode = answer.GetProperty("statusCode");
    string bodyText = answer.GetProperty("body").GetProperty("content").GetString()!;
    Console.WriteLine($"transfer: statusCode {statusCode}, {bodyText.TrimEnd()}");
}

// The curl tool runs curl's own words and writes the download under CURL_MCP_ROOT.
async Task<int> RunCurlAsync(string label, params string[] curlArguments)
{
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    JsonElement run = ParseAnswer(ran);
    int exitCode = run.GetProperty("exitCode").GetInt32();
    string outputText = run.GetProperty("standardOutput").GetProperty("content").GetString()!;
    Console.WriteLine($"{label}: exitCode {exitCode}, {outputText}");
    return exitCode;
}

// surl-mcp get_events: the server's own account of the cut.
async Task PrintAppliedFaultsAsync()
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "fault_applied" },
    });
    foreach (JsonElement appliedFault in events.StructuredContent!.Value.GetProperty("events").EnumerateArray())
    {
        JsonElement ruleId = appliedFault.GetProperty("rule_id");
        JsonElement faultKind = appliedFault.GetProperty("fault_kind");
        Console.WriteLine($"fault_applied: rule {ruleId}, kind {faultKind}");
    }
}

static JsonElement ParseAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
