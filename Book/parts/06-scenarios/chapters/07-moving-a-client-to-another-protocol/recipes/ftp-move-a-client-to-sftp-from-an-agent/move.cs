// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent moves a client from FTP to SFTP: surl-mcp serves both from one store, curl-mcp fetches the
// same report over each, and the copies and the server's recorded logins are compared, over the
// official MCP SDK.
// Run: dotnet run move.cs [-- listing|missing|password|pin|wrong-pin|cutover]
//   (no argument) the report over both protocols, compared, and the logins the server recorded
//   listing       the folder's names over both
//   missing       a file that is not there, over both
//   password      a wrong password, over both
//   pin           SFTP pinned to the server's host key
//   wrong-pin     SFTP pinned to a fingerprint that is not the server's
//   cutover       a server that refuses plaintext passwords: FTP is refused, SFTP is served
// host_key and host_key.pub come from setup: in recipe.yml.
#:package ModelContextProtocol.Core@2.4.0

using System.Security.Cryptography;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string RightPassword = "s3cret";
const string WrongPassword = "wrong";

string scenario = args.Length > 0 ? args[0] : "move";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The report: 3,000 characters of numbered lines, text so that it travels as a string.
IEnumerable<string> numberedRows = Enumerable
    .Range(0, 300)
    .Select(rowNumber => $"row {rowNumber:D5}\n");
string report = string.Concat(numberedRows)[..3000];

// surl-mcp: both listeners, one store, one account, in surl's own words. The old client's password
// crosses the wire in clear, so FTP needs --allow-plaintext-auth, which "cutover" leaves out.
bool shouldAllowPlaintextPasswords = scenario != "cutover";
var surlArguments = new List<string> { "--hostkey", "host_key", "--user", $"alice:{RightPassword}", "--list-directories" };
if (shouldAllowPlaintextPasswords)
{
    surlArguments.Add("--allow-plaintext-auth");
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "ftp://127.0.0.1:0", "sftp://127.0.0.1:0" },
    ["arguments"] = surlArguments,
    ["files"] = new Dictionary<string, string> { ["report.bin"] = report, ["notes.txt"] = "release notes\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string[] boundUrls = startedServer
    .GetProperty("bound_urls")
    .EnumerateArray()
    .Select(url => url.GetString()!)
    .ToArray();
string ftpRoot = boundUrls[0];
string sftpRoot = boundUrls[1];

string serversHostKeyPin = ReadHostKeyPin("host_key.pub");
string strangersHostKeyPin = new string('A', 43);

switch (scenario)
{
    case "move":
        await CompareTheTwoCopiesAsync();
        break;
    case "listing":
        Console.WriteLine($"ftp: {await ListNamesAsync(ftpRoot)}");
        Console.WriteLine($"sftp: {await ListNamesAsync(sftpRoot)}");
        break;
    case "missing":
        await FetchAsync("ftp", ftpRoot + "nope.bin", RightPassword, hostKeyPin: null);
        await FetchAsync("sftp", sftpRoot + "nope.bin", RightPassword, hostKeyPin: null);
        break;
    case "password":
        await FetchAsync("ftp", ftpRoot + "report.bin", WrongPassword, hostKeyPin: null);
        await FetchAsync("sftp", sftpRoot + "report.bin", WrongPassword, hostKeyPin: null);
        break;
    case "pin":
        string? pinnedCopy = await FetchAsync("pinned sftp", sftpRoot + "report.bin", RightPassword, serversHostKeyPin);
        ReportWhetherIdenticalToTheServers(pinnedCopy);
        break;
    case "wrong-pin":
        await FetchAsync("pinned sftp", sftpRoot + "report.bin", RightPassword, strangersHostKeyPin);
        break;
    case "cutover":
        await FetchAsync("ftp", ftpRoot + "report.bin", RightPassword, hostKeyPin: null);
        string? sftpCopy = await FetchAsync("sftp", sftpRoot + "report.bin", RightPassword, hostKeyPin: null);
        ReportWhetherIdenticalToTheServers(sftpCopy);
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

// The report over both protocols, compared with each other and with the server's, then the logins
// surl-mcp recorded for each.
async Task CompareTheTwoCopiesAsync()
{
    string ftpCopy = (await FetchAsync("over ftp", ftpRoot + "report.bin", RightPassword, hostKeyPin: null))!;
    string sftpCopy = (await FetchAsync("over sftp", sftpRoot + "report.bin", RightPassword, hostKeyPin: null))!;

    bool areCopiesIdentical = ftpCopy == sftpCopy;
    bool isFtpCopyTheServers = ftpCopy == report;
    if (areCopiesIdentical && isFtpCopyTheServers)
    {
        Console.WriteLine("the two copies are identical to each other and to the server's");
    }
    else
    {
        Console.WriteLine("the copies DIFFER");
    }

    Console.WriteLine($"ftp logins accepted for alice: {await CountAcceptedLoginsForAliceAsync("ftp")}");
    Console.WriteLine($"sftp logins accepted for alice: {await CountAcceptedLoginsForAliceAsync("sftp")}");
}

void ReportWhetherIdenticalToTheServers(string? copy)
{
    bool isIdentical = copy == report;
    Console.WriteLine(isIdentical ? "identical to the server's" : "DIFFERENT from the server's");
}

// The pin: the SHA-256 of the host key's blob, in base64 without padding, as ssh-keygen -l writes it.
static string ReadHostKeyPin(string publicKeyFile)
{
    string base64Blob = File.ReadAllText(publicKeyFile).Split(' ')[1];
    byte[] blob = Convert.FromBase64String(base64Blob);
    return Convert.ToBase64String(SHA256.HashData(blob)).TrimEnd('=');
}

// One curl-mcp call: the exit code, what curl wrote to standard output. curl-mcp answers in text, as JSON.
async Task<(int ExitCode, string StandardOutput)> RunCurlAsync(params string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;

    int exitCode = answer.GetProperty("exitCode").GetInt32();
    string standardOutput = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    return (exitCode, standardOutput.Replace("\r", ""));
}

// SFTP checks the server's host key: -k skips the check, which is for a key you made yourself, and
// --hostpubsha256 pins it. FTP has no host key to check.
static string[] HostKeyCheckArguments(string url, string? hostKeyPin)
{
    bool isSftp = url.StartsWith("sftp:");
    if (!isSftp)
    {
        return [];
    }

    if (hostKeyPin is null)
    {
        return ["-k"];
    }

    return ["--hostpubsha256", hostKeyPin];
}

// One fetch: the text, or null with the exit code that refused it.
async Task<string?> FetchAsync(string label, string url, string password, string? hostKeyPin)
{
    string[] hostKeyCheck = HostKeyCheckArguments(url, hostKeyPin);
    (int exitCode, string fetchedText) = await RunCurlAsync(["-s", .. hostKeyCheck, "-u", $"alice:{password}", url]);
    if (exitCode != 0)
    {
        Console.WriteLine($"{label}: exit {exitCode}");
        return null;
    }

    Console.WriteLine($"{label}: {fetchedText.Length} bytes");
    return fetchedText;
}

// The names of the root folder: curl -l, one a line, in order.
async Task<string> ListNamesAsync(string folderUrl)
{
    string[] hostKeyCheck = HostKeyCheckArguments(folderUrl, hostKeyPin: null);
    (int _, string listing) = await RunCurlAsync(["-s", "-l", .. hostKeyCheck, "-u", $"alice:{RightPassword}", folderUrl]);
    string[] names = listing.Split('\n', StringSplitOptions.RemoveEmptyEntries);
    return string.Join(" ", names);
}

// The logins surl-mcp judged for one scheme, from its login_judged events: how many were accepted for alice.
async Task<int> CountAcceptedLoginsForAliceAsync(string scheme)
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
        ["scheme"] = scheme,
    });
    return events.StructuredContent!.Value
        .GetProperty("events")
        .EnumerateArray()
        .Where(loginEvent => loginEvent.GetProperty("account").GetString() == "alice")
        .Count(loginEvent => loginEvent.GetProperty("is_accepted").GetBoolean());
}
