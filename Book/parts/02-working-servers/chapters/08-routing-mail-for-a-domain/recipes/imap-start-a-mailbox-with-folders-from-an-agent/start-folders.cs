// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts a mail server whose mailboxes already hold Sent, Drafts and Archive, lists them
// with surl-mcp's list_mailboxes and over IMAP with curl-mcp, uses them, and resets the server.
// Run: dotnet run start-folders.cs [-- <case>]
//   (no argument)  ann and bob with three folders, carol with none, dave and erin with odd names
//   twice          a folders= list that names Sent twice
//   empty          folders= with nothing after it
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string AnnLogin = "ann@example.com:annpass";

string scenario = args.Length > 0 ? args[0] : "folders";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

CallToolResult started = await StartMailServerAsync(surl, AnnFoldersFor(scenario));
JsonElement server = started.StructuredContent!.Value;
if (started.IsError == true)
{
    Console.WriteLine($"start_server: exit_code {server.GetProperty("exit_code")} ({server.GetProperty("exit_code_name")}), {server.GetProperty("lines")[0]}");
    return 1;
}

string serverId = server.GetProperty("server_id").GetString()!;
string imapUrl = server.GetProperty("bound_urls")[0].GetString()!;

Console.WriteLine($"list_mailboxes ann: {await DescribeStoredFoldersAsync("ann@example.com")}");
Console.WriteLine($"curl ann: {FolderNamesIn(await RunCurlAsync(curl, "-u", AnnLogin, imapUrl))}");
Console.WriteLine($"curl carol: {FolderNamesIn(await RunCurlAsync(curl, "-u", "carol@example.com:carolpass", imapUrl))}");
string sentStatus = await RunCurlAsync(curl, "-u", AnnLogin, "-X", "STATUS Sent (MESSAGES)", imapUrl);
Console.WriteLine($"STATUS ann Sent: {sentStatus.Trim()}");

// Names: LIST quotes a space, nests on the slash and implies the parent; %2C is a comma.
string daveListing = await RunCurlAsync(curl, "-u", "dave@example.com:davepass", imapUrl);
Console.Write(daveListing.Replace("\r\n", "\n"));
Console.WriteLine($"list_mailboxes erin: {await DescribeStoredFoldersAsync("erin@example.com")}");

// The folders are each mailbox's own: a message ann's client files in her Sent (IMAP APPEND) is not in bob's.
File.WriteAllText(Path.Combine(workingFolder, "sent.eml"), "From: ann@example.com\r\nTo: bob@example.com\r\nSubject: Minutes\r\n\r\nThe minutes are attached.\r\n");
await RunCurlAsync(curl, "-u", AnnLogin, "-T", "sent.eml", imapUrl + "Sent");
Console.WriteLine($"after APPEND, ann: {await DescribeStoredFoldersAsync("ann@example.com")}");
Console.WriteLine($"after APPEND, bob: {await DescribeStoredFoldersAsync("bob@example.com")}");

// A client may delete a start folder.
await RunCurlAsync(curl, "-u", AnnLogin, "-X", "DELETE Drafts", imapUrl);
Console.WriteLine($"after DELETE Drafts: {FolderNamesIn(await RunCurlAsync(curl, "-u", AnnLogin, imapUrl))}");

// Between tests: reset_server empties every mailbox and puts back the start folders, deleted ones too.
await SeedHelloAsync(surl, serverId, "ann@example.com");
Console.WriteLine($"after seed_mail: {await DescribeStoredFoldersAsync("ann@example.com")}");
await surl.CallToolAsync("reset_server", new Dictionary<string, object?> { ["server_id"] = serverId });
Console.WriteLine($"after reset_server: {await DescribeStoredFoldersAsync("ann@example.com")}");
Console.WriteLine($"after reset_server, bob: {await DescribeStoredFoldersAsync("bob@example.com")}");
return 0;

// The store's view: list_mailboxes, each folder with its message count.
async Task<string> DescribeStoredFoldersAsync(string owner)
{
    CallToolResult listed = await surl.CallToolAsync("list_mailboxes", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = owner,
    });
    IEnumerable<string> foldersWithCounts = listed.StructuredContent!.Value.GetProperty("mailboxes")
        .EnumerateArray()
        .Select(folder => $"{folder.GetProperty("name").GetString()} ({folder.GetProperty("message_count")})");
    return string.Join(", ", foldersWithCounts);
}

static string AnnFoldersFor(string scenario)
{
    return scenario switch
    {
        "twice" => "Sent,Sent",
        "empty" => "",
        _ => "Sent,Drafts,Archive",
    };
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

// IMAP on a free port. ann and bob start with three folders, carol with INBOX only,
// dave with a nested name and one with a space, erin with a comma written %2C.
static async Task<CallToolResult> StartMailServerAsync(McpClient surl, string annFolders)
{
    return await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "imap://127.0.0.1:0" },
        ["arguments"] = new[]
        {
            "--mail-domain", "example.com",
            "--mailbox", $"ann@example.com:annpass;folders={annFolders}",
            "--mailbox", "bob@example.com:bobpass;folders=Sent,Drafts,Archive",
            "--mailbox", "carol@example.com:carolpass",
            "--mailbox", "dave@example.com:davepass;folders=Sent Items,Archive/2026",
            "--mailbox", "erin@example.com:erinpass;folders=Paid%2CUnpaid",
        },
    });
}

static async Task SeedHelloAsync(McpClient surl, string serverId, string recipient)
{
    await surl.CallToolAsync("seed_mail", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["to"] = recipient,
        ["message"] = "Subject: Hello\r\n\r\nHello.\r\n",
    });
}

// The client's view: an IMAP URL with no folder lists them, one "* LIST" line each, name last.
static string FolderNamesIn(string listing)
{
    IEnumerable<string> folderNames = listing
        .Split("\r\n", StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.Split(" \"/\" ")[1]);
    return string.Join(", ", folderNames);
}

// The curl tool runs curl's own arguments and answers in text that is JSON; -s -S keeps only errors.
static async Task<string> RunCurlAsync(McpClient curl, params string[] arguments)
{
    string[] quietArguments = ["-s", "-S", .. arguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = quietArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    return answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
}
