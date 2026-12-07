// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent's side of the conversation, as a C# file-based app: `dotnet run program.cs -- grants`
// (also: no-uploads, group). It starts surl-mcp and curl-mcp over standard input and output with the
// official MCP SDK, calls their tools as an agent would, and prints what the recipe's claims check.
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// grants: reader r, writer rw. no-uploads: the same without --allow-uploads. group: rw goes to a group.
string mode = args[0];

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

List<string> serverOptions = ChooseServerOptions(mode);
string smbUrl = await StartSmbServerAsync(surl, serverOptions);

if (mode == "grants")
{
    await TryEveryGrantAsync();
    return 0;
}

await TryWriterAndReaderAsync();
return 0;

async Task TryEveryGrantAsync()
{
    await RunCurlAsync("writer uploads", "writer:wr1te", "reports/new.txt", "-T", "new.txt");
    await RunCurlAsync("reader reads", "reader:r3ad", "reports/q1.txt");
    await RunCurlAsync("reader reads new", "reader:r3ad", "reports/new.txt");
    await RunCurlAsync("reader uploads", "reader:r3ad", "reports/draft.txt", "-T", "draft.txt");
    await RunCurlAsync("writer reads draft", "writer:wr1te", "reports/draft.txt");
    await RunCurlAsync("carol reads", "carol:c4rol", "reports/q1.txt");
    await RunCurlAsync("carol uploads", "carol:c4rol", "reports/carol.txt", "-T", "draft.txt");
    await RunCurlAsync("carol reads other", "carol:c4rol", "other/o.txt");
    await RunCurlAsync("carol uploads other", "carol:c4rol", "other/draft.txt", "-T", "draft.txt");
    await RunCurlAsync("wrong password", "writer:wrong", "reports/q1.txt");
}

// no-uploads checks the reader can still read; group checks the reader is still refused a write.
async Task TryWriterAndReaderAsync()
{
    await RunCurlAsync("writer uploads", "writer:wr1te", "reports/new.txt", "-T", "new.txt");
    if (mode == "group")
    {
        await RunCurlAsync("reader uploads", "reader:r3ad", "reports/draft.txt", "-T", "draft.txt");
        return;
    }

    await RunCurlAsync("reader reads", "reader:r3ad", "reports/q1.txt");
}

// curl-mcp's curl tool takes curl's own arguments: -T uploads a file from the confined folder.
// Prints the exit code, then the text of standard output, or of standard error when standard output has none.
async Task RunCurlAsync(string label, string login, string path, params string[] uploadArguments)
{
    string[] curlArguments = ["-s", "-S", "-u", login, .. uploadArguments, smbUrl + path];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    JsonElement answer = ReadJsonAnswer(result);
    string text = ReadStreamText(answer, "standardOutput") ?? ReadStreamText(answer, "standardError") ?? "";
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    Console.WriteLine($"{label}: exit {exitCode} {text.Trim()}".TrimEnd());
}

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

// surl-mcp: one server, its options as surl's own words. --share serves a folder as a share and
// --share-access says who may read (r) or also write (rw) it.
static List<string> ChooseServerOptions(string mode)
{
    string siteFolder = mode.Replace("-", "");
    var serverOptions = new List<string>
    {
        "--share", $"reports={siteFolder}/reports",
        "--auth", "ntlmv1",
        "-u", "reader:r3ad",
        "-u", "writer:wr1te",
        "-u", "carol:c4rol",
    };

    bool hasUngrantedShare = mode == "grants";
    bool shouldAllowUploads = mode != "no-uploads";
    bool isWriteGrantedToGroup = mode == "group";
    if (hasUngrantedShare)
    {
        serverOptions.AddRange(["--share", "other=grants/other"]);
    }

    if (shouldAllowUploads)
    {
        serverOptions.Add("--allow-uploads");
    }

    if (isWriteGrantedToGroup)
    {
        serverOptions.AddRange(["--group", "editors=writer", "--share-access", "reports=reader:r,@editors:rw"]);
        return serverOptions;
    }

    serverOptions.AddRange(["--share-access", "reports=reader:r,writer:rw"]);
    return serverOptions;
}

static async Task<string> StartSmbServerAsync(McpClient surl, List<string> serverOptions)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "smb://127.0.0.1:0" },
        ["arguments"] = serverOptions,
    });
    return started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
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
