// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent's side of the conversation, as a C# file-based app: `dotnet run program.cs -- allow`
// (also: closed, small). It starts surl-mcp and curl-mcp over standard input and output with the
// official MCP SDK, calls their tools as an agent would, and prints what the recipe's claims check.
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// allow: uploads on. closed: the default, read-only. small: uploads on, but only 10 bytes of them.
string mode = args[0];

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

List<string> serverOptions = ChooseServerOptions(mode);
JsonElement boundUrls = await StartServerAsync(surl, serverOptions);
string smbReportUrl = boundUrls[0].GetString()! + "docs/report.txt";
string httpReportUrl = boundUrls[1].GetString()! + "docs/report.txt";

// curl-mcp's curl tool takes curl's own arguments: -T uploads a file from the confined folder.
await RunCurlAsync(curl, "upload", "-s", "-S", "-u", "alice:s3cret", "-T", "report.txt", smbReportUrl);
if (mode != "allow")
{
    await RunCurlAsync(curl, "read over SMB", "-s", "-S", "-u", "alice:s3cret", smbReportUrl);
    return 0;
}

await RunCurlAsync(curl, "read over HTTP", "-s", "--digest", "-u", "alice:s3cret", httpReportUrl);
await RunCurlAsync(curl, "read over SMB", "-s", "-S", "-u", "alice:s3cret", smbReportUrl);
await RunCurlAsync(curl, "upload again", "-s", "-S", "-u", "alice:s3cret", "-T", "report2.txt", smbReportUrl);
await RunCurlAsync(curl, "read over SMB", "-s", "-S", "-u", "alice:s3cret", smbReportUrl);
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

// surl-mcp: one server, two listeners on the folder site-<mode>. Its options go in as surl's own words:
// the directory, the account, NTLMv1 for SMB and Digest for HTTP, and the loosenings under test.
static List<string> ChooseServerOptions(string mode)
{
    var serverOptions = new List<string> { "--directory", "site-" + mode, "-u", "alice:s3cret", "--auth", "ntlmv1,digest" };
    bool shouldAllowUploads = mode != "closed";
    bool isFileSizeCapped = mode == "small";
    if (shouldAllowUploads)
    {
        serverOptions.Add("--allow-uploads");
    }

    if (isFileSizeCapped)
    {
        serverOptions.AddRange(["--max-filesize", "10"]);
    }

    return serverOptions;
}

static async Task<JsonElement> StartServerAsync(McpClient surl, List<string> serverOptions)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "smb://127.0.0.1:0", "http://127.0.0.1:0" },
        ["arguments"] = serverOptions,
    });
    return started.StructuredContent!.Value.GetProperty("bound_urls");
}

// One curl run: prints the exit code, then the text of standard output, or of standard error when
// standard output has none.
static async Task RunCurlAsync(McpClient curl, string label, params string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    JsonElement answer = ReadJsonAnswer(result);
    string text = ReadStreamText(answer, "standardOutput") ?? ReadStreamText(answer, "standardError") ?? "";
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    Console.WriteLine($"{label}: exit {exitCode} {text.Trim()}".TrimEnd());
}

// A stream's text, or null when curl wrote nothing to it.
static string? ReadStreamText(JsonElement answer, string streamName)
{
    JsonElement stream = answer.GetProperty(streamName);
    if (stream.ValueKind is not JsonValueKind.Object)
    {
        return null;
    }

    string? text = stream.GetProperty("content").GetString();
    return string.IsNullOrEmpty(text) ? null : text;
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
