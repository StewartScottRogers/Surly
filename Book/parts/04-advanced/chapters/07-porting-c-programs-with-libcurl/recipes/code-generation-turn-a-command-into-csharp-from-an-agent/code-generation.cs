// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent turns a curl command it worked out into C# and PowerShell through curl-mcp, for a person to keep.
// Run: dotnet run code-generation.cs -- <case>
//   get             fetch a file with --csharp get.cs and --powershell get.ps1 (the default)
//   post            a POST with a header and a body, written to post.cs and post.ps1
//   login           a Basic login to a server with an account, written to login.ps1
//   post-anonymous  the same POST to a server started with --allow-anonymous
//   digest          a Digest login to a server with an account, written to digest.ps1
//   missing-folder-silent  the missing folder again, with -s
//   refused         the same fetch from a server stopped first, written to refused.cs
//   missing-folder  --csharp into a folder that does not exist
//   standard-output --csharp - (standard output)
//   outside-root    --csharp into a file outside the folder curl-mcp is confined to
//   extended-help   ask curl which options make up the code-generation feature
#:package ModelContextProtocol.Core@2.4.0

using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "get";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// surl-mcp: a server on a free port, holding one file in memory; for the login, one that also has an account.
string[] serverOptions = scenario switch
{
    "login" or "digest" => ["--user", "ann:secret"],
    "post-anonymous" => ["--allow-anonymous"],
    _ => [],
};
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    ["arguments"] = serverOptions,
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string helloUrl = startedServer.GetProperty("bound_urls")[0].GetString()! + "hello.txt";

if (scenario == "refused")
{
    var stopArguments = new Dictionary<string, object?> { ["server_id"] = serverId };
    await surl.CallToolAsync("stop_server", stopArguments);
}

string[] curlArguments = scenario switch
{
    "get" => ["-s", "--csharp", "get.cs", "--powershell", "get.ps1", helloUrl],
    "post" => ["-s", "-H", "X-Trace: run-42", "-d", "name=surly&size=16", "--csharp", "post.cs", "--powershell", "post.ps1", helloUrl],
    "login" => ["-s", "-u", "ann:secret", "--powershell", "login.ps1", helloUrl],
    "refused" => ["-s", "--csharp", "refused.cs", helloUrl],
    "missing-folder" => ["--csharp", "nosuch/get.cs", helloUrl],
    "missing-folder-silent" => ["-s", "--csharp", "nosuch/get.cs", helloUrl],
    "post-anonymous" => ["-s", "-H", "X-Trace: run-42", "-d", "name=surly&size=16", helloUrl],
    "digest" => ["-s", "--digest", "-u", "ann:secret", "--powershell", "digest.ps1", helloUrl],
    "standard-output" => ["--csharp", "-", helloUrl],
    "outside-root" => ["-s", "--csharp", "../get.cs", helloUrl],
    "extended-help" => ["--extended-help"],
    _ => throw new ArgumentException($"unknown case: {scenario}"),
};

// A file left by an earlier run would be read as this one's.
string[] codeFiles = curlArguments
    .Where(argument => argument.EndsWith(".cs", StringComparison.Ordinal) || argument.EndsWith(".ps1", StringComparison.Ordinal))
    .ToArray();
foreach (string codeFile in codeFiles.Where(File.Exists))
{
    File.Delete(codeFile);
}

// curl-mcp: the curl tool runs the command line in-process, inside CURL_MCP_ROOT.
CallToolResult curlRun = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
string answerText = curlRun.Content.OfType<TextContentBlock>().Single().Text;
JsonElement answer = JsonDocument.Parse(answerText).RootElement;
Console.WriteLine($"curl: exitCode {answer.GetProperty("exitCode").GetRawText()}, tool error {YesOrNo(curlRun.IsError == true)}");

JsonElement failure = answer.GetProperty("failure");
bool isPathRefused = failure is { ValueKind: JsonValueKind.Object } && failure.GetProperty("kind").GetString() == "PathRefused";
if (isPathRefused)
{
    // A refused path is refused before curl runs; the rest of the text names the folders, which vary.
    string failureText = failure.GetProperty("text").GetString()!;
    string refusal = failureText[..failureText.IndexOf(" resolves to", StringComparison.Ordinal)];
    Console.WriteLine($"failure: PathRefused, {refusal}");
    return 1;
}

if (scenario == "extended-help")
{
    string help = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string featureLine = SplitLines(help).Single(line => line.StartsWith("code-generation:", StringComparison.Ordinal));
    Console.WriteLine($"standardOutput: {featureLine}");
    return 0;
}

PrintStream(answer, "standardOutput");
PrintWarnings(answer);

// The code files, written into the folder both hosts and this program share.
foreach (string codeFile in codeFiles)
{
    PrintCodeFile(codeFile);
}

if (scenario == "login")
{
    PrintPasswordCheck("login.ps1");
}

return curlRun.IsError == true ? 1 : 0;

static Task<McpClient> StartHostAsync(string command, string rootVariable, string rootFolder)
{
    var transportOptions = new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = rootFolder },
    };
    return McpClient.CreateAsync(new StdioClientTransport(transportOptions));
}

static void PrintStream(JsonElement answer, string streamName)
{
    string content = answer.GetProperty(streamName).GetProperty("content").GetString()!;
    foreach (string line in SplitLines(content))
    {
        Console.WriteLine($"{streamName}: {line}");
    }
}

// Without -s standardError also holds the progress meter; only curl's own warnings and errors are kept.
static void PrintWarnings(JsonElement answer)
{
    string standardError = answer.GetProperty("standardError").GetProperty("content").GetString()!;
    IEnumerable<string> warnings = SplitLines(standardError)
        .Where(line => line.StartsWith("Warning:", StringComparison.Ordinal) || line.StartsWith("curl:", StringComparison.Ordinal));
    foreach (string warning in warnings)
    {
        Console.WriteLine($"standardError: {warning}");
    }
}

static void PrintCodeFile(string codeFile)
{
    if (!File.Exists(codeFile))
    {
        Console.WriteLine($"{codeFile}: no file");
        return;
    }

    foreach (string line in SplitLines(File.ReadAllText(codeFile)))
    {
        Console.WriteLine($"{codeFile}: {HidePort(line)}");
    }
}

// The generated code carries a login as a Basic field: base64, which anyone who reads the file can decode.
static void PrintPasswordCheck(string codeFile)
{
    Match basicField = Regex.Match(File.ReadAllText(codeFile), @"'Authorization' = 'Basic ([A-Za-z0-9+/=]+)'");
    if (!basicField.Success)
    {
        Console.WriteLine($"{codeFile}: no password");
        return;
    }

    string userAndPassword = Encoding.UTF8.GetString(Convert.FromBase64String(basicField.Groups[1].Value));
    Console.WriteLine($"{codeFile}: password in clear once decoded, {userAndPassword}");
}

static IEnumerable<string> SplitLines(string text) =>
    text.Replace("\r", "").Split('\n', StringSplitOptions.RemoveEmptyEntries);

// The port changes from run to run.
static string HidePort(string line) => Regex.Replace(line, @"127\.0\.0\.1:\d+", "127.0.0.1:PORT");

static string YesOrNo(bool answer) => answer ? "yes" : "no";
