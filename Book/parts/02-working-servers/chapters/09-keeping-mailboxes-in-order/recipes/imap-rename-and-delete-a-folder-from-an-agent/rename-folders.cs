// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tidies a mailbox's folders over IMAP through curl-mcp, RENAME and DELETE, reads the
// server's refusal when a command is wrong, and checks each step against surl-mcp's list_mailboxes.
// Run: dotnet run rename-folders.cs [-- <case>]
//   (no argument)  RENAME Old Archive, then LIST
//   keeps          the renamed folder's messages
//   gone           STATUS of the old name
//   delete         DELETE Drafts
//   no-rename      RENAME a folder that does not exist
//   no-delete      DELETE a folder that is already gone
//   onto           RENAME onto a name in use
//   delete-inbox   DELETE INBOX
//   rename-inbox   RENAME INBOX
//   delete-full    DELETE a folder that holds messages
//   path           RENAME to a name with a slash
//   parent         DELETE the implied parent of that path
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string Owner = "ann@example.com";
const string OwnerCredentials = "ann@example.com:annpass";
string caseName = args.Length > 0 ? args[0] : "rename";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

JsonElement startedServer = await StartImapServerAsync(surl);
string serverId = startedServer.GetProperty("server_id").GetString()!;
string imapUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

// Two orders into Old and one into INBOX with IMAP APPEND, which is curl -T; each is stored before curl exits.
// curl-mcp reads the two files from CURL_MCP_ROOT, which recipe.yml's fixtures wrote.
await RunCurlAsync("-u", OwnerCredentials, "-T", "first.eml", imapUrl + "Old");
await RunCurlAsync("-u", OwnerCredentials, "-T", "second.eml", imapUrl + "Old");
await RunCurlAsync("-u", OwnerCredentials, "-T", "first.eml", imapUrl + "INBOX");

switch (caseName)
{
    case "rename":
        await SendCommandAsync("RENAME Old Archive");
        Console.WriteLine(await ListFoldersOverImapAsync());
        break;

    case "keeps":
        await SendCommandAsync("RENAME Old Archive");
        Console.WriteLine($"folders: {await DescribeStoreFoldersAsync()}");
        break;

    case "gone":
        await SendCommandAsync("RENAME Old Archive");
        await ReportRefusalAsync("STATUS Old (MESSAGES)");
        Console.WriteLine($"folders: {await DescribeStoreFoldersAsync()}");
        break;

    case "delete":
        await SendCommandAsync("DELETE Drafts");
        Console.WriteLine($"folders: {await DescribeStoreFoldersAsync()}");
        break;

    case "no-rename":
        await ReportRefusalAsync("RENAME Nowhere Elsewhere");
        Console.WriteLine($"folders: {await DescribeStoreFoldersAsync()}");
        break;

    case "no-delete":
        await SendCommandAsync("DELETE Drafts");
        await ReportRefusalAsync("DELETE Drafts");
        Console.WriteLine($"folders: {await DescribeStoreFoldersAsync()}");
        break;

    case "onto":
        await ReportRefusalAsync("RENAME Keep Old");
        Console.WriteLine($"folders: {await DescribeStoreFoldersAsync()}");
        break;

    case "delete-inbox":
        await ReportRefusalAsync("DELETE INBOX");
        Console.WriteLine($"folders: {await DescribeStoreFoldersAsync()}");
        break;

    case "rename-inbox":
        await ReportExitCodeAsync("RENAME INBOX Mail2025");
        Console.WriteLine($"folders: {await DescribeStoreFoldersAsync()}");
        JsonElement status = await SendCommandAsync("STATUS INBOX (MESSAGES)");
        Console.WriteLine($"STATUS INBOX: {StandardOutput(status)}");
        break;

    case "delete-full":
        Console.WriteLine($"before: {await DescribeStoreFoldersAsync()}");
        await ReportExitCodeAsync("DELETE Old");
        Console.WriteLine($"after: {await DescribeStoreFoldersAsync()}");
        break;

    case "path":
        await SendCommandAsync("RENAME Keep Work/Notes");
        Console.WriteLine(await ListFoldersOverImapAsync());
        break;

    case "parent":
        await SendCommandAsync("RENAME Keep Work/Notes");
        await ReportRefusalAsync("DELETE Work");
        Console.WriteLine($"folders: {await DescribeStoreFoldersAsync()}");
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

// IMAP on a free port, example.com, ann with the folders Old, Drafts and Keep.
static async Task<JsonElement> StartImapServerAsync(McpClient surl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "imap://127.0.0.1:0" },
        ["arguments"] = new[] { "--mail-domain", "example.com", "--mailbox", $"{OwnerCredentials};folders=Old,Drafts,Keep" },
    });
    return started.StructuredContent!.Value;
}

// One IMAP command with -X; a URL with no folder sends it straight after the login.
async Task<JsonElement> SendCommandAsync(string command) =>
    await RunCurlAsync("-u", OwnerCredentials, "-X", command, imapUrl);

// A plain fetch of the root URL is a LIST.
async Task<string> ListFoldersOverImapAsync()
{
    JsonElement listed = await RunCurlAsync("-u", OwnerCredentials, imapUrl);
    return StandardOutput(listed);
}

// A refusal is curl's exit code and the server's tagged reply, read from -v.
async Task ReportRefusalAsync(string command)
{
    JsonElement failed = await RunCurlAsync("-v", "-u", OwnerCredentials, "-X", command, imapUrl);
    string standardError = failed.GetProperty("standardError").GetProperty("content").GetString()!;
    string taggedReply = standardError
        .Split('\n')
        .Select(line => line.Trim())
        .FirstOrDefault(IsTaggedRefusal)
        ?? "(no refusal)";
    Console.WriteLine($"{command}: curl exit {failed.GetProperty("exitCode")}, {taggedReply}");
}

async Task ReportExitCodeAsync(string command)
{
    JsonElement answer = await RunCurlAsync("-u", OwnerCredentials, "-X", command, imapUrl);
    Console.WriteLine($"{command}: curl exit {answer.GetProperty("exitCode")}");
}

static bool IsTaggedRefusal(string line)
{
    bool isTagged = line.StartsWith("< A00");
    bool isRefusal = line.Contains(" NO ") || line.Contains(" BAD ");
    return isTagged && isRefusal;
}

// The server's own view: each folder and how many messages it holds, from list_mailboxes.
async Task<string> DescribeStoreFoldersAsync()
{
    CallToolResult listed = await surl.CallToolAsync("list_mailboxes", new Dictionary<string, object?> { ["server_id"] = serverId, ["owner"] = Owner });
    IEnumerable<string> folderCounts = listed.StructuredContent!.Value
        .GetProperty("mailboxes")
        .EnumerateArray()
        .Select(mailbox => $"{mailbox.GetProperty("name").GetString()} {mailbox.GetProperty("message_count")}");
    return string.Join(", ", folderCounts);
}

static string StandardOutput(JsonElement curlAnswer) =>
    curlAnswer.GetProperty("standardOutput").GetProperty("content").GetString()!.Trim();

// The curl tool runs curl's own arguments and answers in text that is JSON; -s -S keeps only errors.
async Task<JsonElement> RunCurlAsync(params string[] curlArguments)
{
    string[] quietArguments = ["-s", "-S", .. curlArguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = quietArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}
