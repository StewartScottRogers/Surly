// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent files mail over IMAP through curl-mcp, CREATE, COPY or MOVE, STORE and EXPUNGE, and checks
// each step against surl-mcp's list_mailboxes and list_messages.
// Run: dotnet run file-mail.cs [-- <case>]
//   (no argument)  create, copy, mark deleted, expunge
//   exists         CREATE a folder that exists
//   no-folder      COPY into a folder that does not exist
//   no-message     COPY a message number the folder does not have
//   stops          file into a folder that does not exist: nothing is deleted
//   keeps          COPY alone
//   flags          COPY a flagged message
//   deleted        mark a message deleted, no EXPUNGE
//   expunge        EXPUNGE it
//   move           MOVE
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string Owner = "ann@example.com";
const string OwnerCredentials = "ann@example.com:annpass";
string caseName = args.Length > 0 ? args[0] : "file";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

JsonElement startedServer = await StartImapServerAsync(surl);
string serverId = startedServer.GetProperty("server_id").GetString()!;
string imapUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

for (int orderNumber = 1; orderNumber <= 3; orderNumber++)
{
    bool hasArrived = await SeedOrderAsync(orderNumber);
    if (!hasArrived)
    {
        Console.WriteLine($"message {orderNumber} never arrived");
        return 1;
    }
}

switch (caseName)
{
    case "exists":
        await SendCommandAsync("", "CREATE Archive");
        await ReportRefusalAsync("", "CREATE Archive");
        Console.WriteLine($"folders: {await DescribeFolderCountsAsync()}");
        return 0;

    case "no-folder":
        await ReportRefusalAsync("INBOX", "COPY 1 Nowhere");
        Console.WriteLine($"folders: {await DescribeFolderCountsAsync()}");
        return 0;

    case "no-message":
        await SendCommandAsync("", "CREATE Archive");
        await ReportRefusalAsync("INBOX", "COPY 9 Archive");
        Console.WriteLine($"folders: {await DescribeFolderCountsAsync()}");
        return 0;

    case "stops":
        await ReportStoppedFilingAsync();
        Console.WriteLine($"folders: {await DescribeFolderCountsAsync()}");
        return 0;
}

await SendCommandAsync("", "CREATE Archive");

switch (caseName)
{
    case "keeps":
        await SendCommandAsync("INBOX", "COPY 2 Archive");
        Console.WriteLine($"after COPY 2: {await DescribeFolderCountsAsync()}");
        return 0;

    case "flags":
        await SendCommandAsync("INBOX", @"STORE 2 +FLAGS (\Flagged)");
        await SendCommandAsync("INBOX", "COPY 2 Archive");
        Console.WriteLine($"FLAGGED in Archive: {await ReadCurlOutputAsync("-u", OwnerCredentials, imapUrl + "Archive?FLAGGED")}");
        Console.WriteLine($"FLAGGED in INBOX: {await ReadCurlOutputAsync("-u", OwnerCredentials, imapUrl + "INBOX?FLAGGED")}");
        return 0;

    case "move":
        Console.WriteLine($"before: {await DescribeFolderCountsAsync()}");
        JsonElement moved = await RunCurlAsync("-v", "-u", OwnerCredentials, "-X", "MOVE 1 Archive", imapUrl + "INBOX");
        string moveReply = FindVerboseLine(moved, line => line.EndsWith("OK MOVE completed"));
        Console.WriteLine($"MOVE 1 Archive: {moveReply}");
        Console.WriteLine($"after MOVE 1: {await DescribeFolderCountsAsync()}");
        return 0;
}

// The filing itself: copy order 1, mark the original deleted, expunge it.
await SendCommandAsync("INBOX", "COPY 1 Archive");
Console.WriteLine($"copied: {await DescribeFolderCountsAsync()}");
JsonElement stored = await SendCommandAsync("INBOX", @"STORE 1 +FLAGS (\Deleted)");
Console.WriteLine($"STORE: {StandardOutput(stored)}");

if (caseName == "deleted")
{
    await ReportMarkedButNotExpungedAsync();
    return 0;
}

JsonElement expunged = await SendCommandAsync("INBOX", "EXPUNGE");
Console.WriteLine($"EXPUNGE: {StandardOutput(expunged)}");
Console.WriteLine($"filed: {await DescribeFolderCountsAsync()}");
if (caseName == "expunge")
{
    JsonElement status = await SendCommandAsync("", "STATUS INBOX (MESSAGES UIDNEXT)");
    Console.WriteLine($"STATUS: {StandardOutput(status)}");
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

// IMAP on a free port, example.com, one mailbox.
static async Task<JsonElement> StartImapServerAsync(McpClient surl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "imap://127.0.0.1:0" },
        ["arguments"] = new[] { "--mail-domain", "example.com", "--mailbox", OwnerCredentials },
    });
    return started.StructuredContent!.Value;
}

// One order into ann's INBOX, waited for, with a bound, by its delivery event.
async Task<bool> SeedOrderAsync(int orderNumber)
{
    await surl.CallToolAsync("seed_mail", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["to"] = Owner,
        ["message"] = $"From: shop@example.com\r\nTo: {Owner}\r\nSubject: Order {orderNumber} shipped\r\n\r\nOn its way.\r\n",
    });
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "mail",
        ["name"] = $"{Owner}/INBOX/;UID={orderNumber}",
        ["timeout_ms"] = 10_000,
    });
    return waited.StructuredContent!.Value.TryGetProperty("event", out _);
}

// The server's own view: how many messages each folder holds.
async Task<string> DescribeFolderCountsAsync()
{
    CallToolResult listed = await surl.CallToolAsync("list_mailboxes", new Dictionary<string, object?> { ["server_id"] = serverId, ["owner"] = Owner });
    IEnumerable<string> folderCounts = listed.StructuredContent!.Value
        .GetProperty("mailboxes")
        .EnumerateArray()
        .Select(mailbox => $"{mailbox.GetProperty("name").GetString()} {mailbox.GetProperty("message_count")}");
    return string.Join(", ", folderCounts);
}

async Task ReportMarkedButNotExpungedAsync()
{
    CallToolResult listed = await surl.CallToolAsync("list_messages", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = Owner,
        ["mailbox"] = "INBOX",
    });
    JsonElement firstMessage = listed.StructuredContent!.Value.GetProperty("messages")[0];
    string deletedSearch = await ReadCurlOutputAsync("-u", OwnerCredentials, imapUrl + "INBOX?DELETED");
    Console.WriteLine($"DELETED in INBOX: {deletedSearch}");
    IEnumerable<string?> flags = firstMessage.GetProperty("flags").EnumerateArray().Select(flag => flag.GetString());
    Console.WriteLine($"list_messages UID {firstMessage.GetProperty("uid")}: {string.Join(" ", flags)}");
    Console.WriteLine($"marked: {await DescribeFolderCountsAsync()}");
}

// One IMAP command with -X; the folder in the URL is selected first. A refused command stops the program,
// so a COPY that failed is never followed by the STORE and EXPUNGE that delete the original.
async Task<JsonElement> SendCommandAsync(string folder, string command)
{
    JsonElement answer = await RunCurlAsync("-u", OwnerCredentials, "-X", command, imapUrl + folder);
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    if (exitCode != 0)
    {
        throw new InvalidOperationException($"{command}: curl exit {exitCode}");
    }

    return answer;
}

async Task ReportStoppedFilingAsync()
{
    try
    {
        await SendCommandAsync("INBOX", "COPY 1 Nowhere");
        await SendCommandAsync("INBOX", @"STORE 1 +FLAGS (\Deleted)");
        await SendCommandAsync("INBOX", "EXPUNGE");
        Console.WriteLine("filed");
    }
    catch (InvalidOperationException refused)
    {
        Console.WriteLine($"stopped at {refused.Message}");
    }
}

// A refusal is curl's exit code and the server's tagged reply, read from -v.
async Task ReportRefusalAsync(string folder, string command)
{
    JsonElement failed = await RunCurlAsync("-v", "-u", OwnerCredentials, "-X", command, imapUrl + folder);
    string taggedReply = FindVerboseLine(failed, IsTaggedRefusal);
    Console.WriteLine($"{command}: curl exit {failed.GetProperty("exitCode")}, {taggedReply}");
}

static bool IsTaggedRefusal(string line)
{
    bool isTagged = line.StartsWith("< A00");
    bool isRefusal = line.Contains(" NO ") || line.Contains(" BAD ");
    return isTagged && isRefusal;
}

async Task<string> ReadCurlOutputAsync(params string[] curlArguments)
{
    JsonElement answer = await RunCurlAsync(curlArguments);
    return StandardOutput(answer);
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

// -v writes the server's replies to standard error, one "< " line each.
static string FindVerboseLine(JsonElement curlAnswer, Func<string, bool> isWanted)
{
    string standardError = curlAnswer.GetProperty("standardError").GetProperty("content").GetString()!;
    return standardError
        .Split('\n')
        .Select(line => line.Trim())
        .First(isWanted);
}
