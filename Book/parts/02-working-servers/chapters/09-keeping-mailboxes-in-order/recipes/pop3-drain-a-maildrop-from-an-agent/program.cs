// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent drains a POP3 maildrop: surl-mcp starts the mail server and seeds three messages, curl-mcp's curl tool
// retrieves each into a file and deletes each, and surl-mcp's list_messages confirms the store is empty. There is
// no delete tool: a POP3 client deletes. Over the official MCP SDK.
// Run: dotnet run program.cs -- <case>
//   drain         retrieve messages 1 to 3 into files, then DELE each (the default)
//   whole         the files hold the three orders, byte for byte what was seeded
//   next-session  a new session lists nothing
//   count         the store after the drain, with list_messages
//   empty         retrieve message 1 of the drained maildrop
//   listing       the listing before the drain: three lines, sizes list_messages gives
//   unwritable    the folder for the files does not exist: the save fails before any DELE
//   unwritable-kept  the same, and the store after it
//   rset          DELE each, then RSET, in one session
//   rset-kept     the same, and a new session's listing
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string Owner = "ann@example.com";
const string OwnerCredentials = "ann@example.com:annpass";
string caseName = args.Length > 0 ? args[0] : "drain";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. The files go in a folder of their
// own under it, made for this case and removed at the end.
string workingFolder = Directory.GetCurrentDirectory();
string drainFolder = "drain-" + caseName;
Directory.CreateDirectory(Path.Combine(workingFolder, drainFolder));

await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

JsonElement startedServer = await StartPop3ServerAsync(surl);
string serverId = startedServer.GetProperty("server_id").GetString()!;
string pop3Url = startedServer.GetProperty("bound_urls")[0].GetString()!;
long lastEndedSequence = 0;
string[] subjects = ["Order 1 shipped", "Order 2 shipped", "Order 3 shipped"];

try
{
    await SeedOrdersAsync();
    return await RunCaseAsync();
}
finally
{
    // The server is stopped before its folder goes.
    await surl.CallToolAsync("stop_server", new Dictionary<string, object?> { ["server_id"] = serverId });
    Directory.Delete(Path.Combine(workingFolder, drainFolder), true);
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

// POP3 on a free port for example.com, one mailbox.
static async Task<JsonElement> StartPop3ServerAsync(McpClient surl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "pop3://127.0.0.1:0" },
        ["arguments"] = new[] { "--mail-domain", "example.com", "--mailbox", OwnerCredentials },
    });
    return started.StructuredContent!.Value;
}

// One order as a message: the lines end in carriage return and line feed, as a message's do.
static string ComposeOrder(string subject) =>
    $"From: shop@example.com\r\nTo: {Owner}\r\nSubject: {subject}\r\n\r\nYour order is on its way.\r\n";

// Three orders, put in as a delivery does; seed_mail answers once each is stored.
async Task SeedOrdersAsync()
{
    foreach (string subject in subjects)
    {
        await surl.CallToolAsync("seed_mail", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["to"] = Owner,
            ["message"] = ComposeOrder(subject),
        });
    }
}

async Task<int> RunCaseAsync()
{
    switch (caseName)
    {
        case "listing":
            await CompareListingWithStoreAsync();
            return 0;
        case "unwritable" or "unwritable-kept":
            await DrainIntoMissingFolderAsync(shouldReportStore: caseName == "unwritable-kept");
            return 0;
        case "rset" or "rset-kept":
            await MarkEveryMessageThenResetAsync(shouldListNextSession: caseName == "rset-kept");
            return 0;
    }

    // The drain: every message is retrieved into a file first, and only then deleted, in one curl run.
    CurlRun drained = await DrainAsync(drainFolder);

    switch (caseName)
    {
        case "whole":
            CompareSavedFilesWithSeededOrders();
            return 0;
        case "next-session":
            await ReportNextSessionListingAsync();
            return 0;
        case "count":
            Console.WriteLine($"in the store after the drain: {await CountStoredMessagesAsync()}");
            return 0;
        case "empty":
            await RetrieveFromDrainedMaildropAsync();
            return 0;
        default:
            int savedFileCount = Directory.GetFiles(Path.Combine(workingFolder, drainFolder), "msg*.eml").Length;
            Console.WriteLine($"drain: curl exit {drained.ExitCode}, files {savedFileCount}");
            return 0;
    }
}

async Task CompareListingWithStoreAsync()
{
    CurlRun listing = await RunCurlAsync("-u", OwnerCredentials, pop3Url);
    JsonElement[] storedMessages = await ListStoredMessagesAsync();
    IEnumerable<long> listedSizes = listing.OutputLines.Select(line => long.Parse(line.Split(' ')[1]));
    IEnumerable<long> storedSizes = storedMessages.Select(message => message.GetProperty("size").GetInt64());
    bool isSameSizes = listedSizes.SequenceEqual(storedSizes);
    Console.WriteLine($"listing: {listing.OutputLines.Length} messages, octets match list_messages: {isSameSizes}");
}

async Task DrainIntoMissingFolderAsync(bool shouldReportStore)
{
    CurlRun failed = await DrainAsync("nosuch");
    Console.WriteLine($"drain: curl exit {failed.ExitCode}, no DELE sent: {failed.StandardError.Trim()}");
    if (shouldReportStore)
    {
        Console.WriteLine($"in the store: {await CountStoredMessagesAsync()}");
    }
}

async Task MarkEveryMessageThenResetAsync(bool shouldListNextSession)
{
    // DELE marks each message; RSET, in the same curl run and so the same session, unmarks every one.
    CurlRun undone = await RunCurlAsync("-X", "DELE", "-u", OwnerCredentials, pop3Url + "[1-3]", "--next", "-X", "RSET", "-u", OwnerCredentials, pop3Url);
    Console.WriteLine($"DELE for each, then RSET in one session: curl exit {undone.ExitCode}");
    if (shouldListNextSession)
    {
        await ReportNextSessionListingAsync();
    }
}

void CompareSavedFilesWithSeededOrders()
{
    foreach (int messageNumber in Enumerable.Range(1, subjects.Length))
    {
        string fileName = $"msg{messageNumber}.eml";
        string savedText = File.ReadAllText(Path.Combine(workingFolder, drainFolder, fileName));
        string subjectLine = savedText.Split("\r\n").First(line => line.StartsWith("Subject: "));
        bool isSameAsSeeded = savedText == ComposeOrder(subjects[messageNumber - 1]);
        Console.WriteLine($"{fileName}: {subjectLine}, same as seeded: {isSameAsSeeded}");
    }
}

async Task ReportNextSessionListingAsync()
{
    CurlRun listing = await RunCurlAsync("-u", OwnerCredentials, pop3Url);
    Console.WriteLine($"next session lists {listing.OutputLines.Length} messages");
}

async Task RetrieveFromDrainedMaildropAsync()
{
    CurlRun retrieval = await RunCurlAsync("-v", "-u", OwnerCredentials, pop3Url + "1");
    string refusal = retrieval.StandardError
        .Split('\n')
        .First(line => line.Contains("-ERR"))
        .Trim();
    Console.WriteLine($"RETR 1 of the drained maildrop: curl exit {retrieval.ExitCode}, {refusal}");
}

// One curl run is the whole drain: retrieve [1-3] into files, and after --next delete [1-3], over one POP3 session.
// --fail-early ends the run at the first failure, so a message that could not be saved is never deleted.
// The URL's range is curl's, so the tool is given one URL for three message numbers, and -o names a file for each.
async Task<CurlRun> DrainAsync(string intoFolder) =>
    await RunCurlAsync("--fail-early", "-u", OwnerCredentials, "-o", $"{intoFolder}/msg#1.eml", pop3Url + "[1-3]", "--next", "-u", OwnerCredentials, "-X", "DELE", pop3Url + "[1-3]");

async Task<int> CountStoredMessagesAsync()
{
    JsonElement[] storedMessages = await ListStoredMessagesAsync();
    return storedMessages.Length;
}

// The store as list_messages shows it, read with no client: one element a message.
async Task<JsonElement[]> ListStoredMessagesAsync()
{
    CallToolResult listed = await surl.CallToolAsync("list_messages", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = Owner,
        ["mailbox"] = "INBOX",
    });
    return listed.StructuredContent!.Value
        .GetProperty("messages")
        .EnumerateArray()
        .ToArray();
}

// The curl tool runs curl's own arguments and answers in text that is JSON; -s keeps the progress meter out and -S
// puts an error message back. A deletion takes effect when the session ends with QUIT, which curl sends when its
// run ends, so the agent waits for the server to record the end of that connection, with a bound that only a failure
// reaches, before it reads anything the run changed. Each run is one connection, so each wait takes the next event.
async Task<CurlRun> RunCurlAsync(params string[] curlArguments)
{
    string[] quietArguments = ["-S", "-s", .. curlArguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = quietArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    bool isJsonAnswer = answerText.StartsWith('{');
    if (!isJsonAnswer)
    {
        // The tool could not run curl at all: a tool error with a plain text, and no session to wait for.
        return new CurlRun(-1, "", answerText);
    }

    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    await WaitForEndOfSessionAsync();
    return new CurlRun(
        answer.GetProperty("exitCode").GetInt32(),
        answer.GetProperty("standardOutput").GetProperty("content").GetString()!,
        answer.GetProperty("standardError").GetProperty("content").GetString()!);
}

async Task WaitForEndOfSessionAsync()
{
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["after_sequence"] = lastEndedSequence,
        ["kinds"] = new[] { "exchange_ended" },
        ["timeout_ms"] = 10_000,
    });
    JsonElement waitAnswer = waited.StructuredContent!.Value;
    JsonElement endedEvent = waitAnswer.TryGetProperty("event", out JsonElement innerEvent) ? innerEvent : waitAnswer;
    bool hasSequence = endedEvent.TryGetProperty("sequence", out JsonElement sequence);
    if (!hasSequence)
    {
        throw new TimeoutException("the server did not end curl's session in 10 s");
    }

    lastEndedSequence = sequence.GetInt64();
}

record CurlRun(int ExitCode, string StandardOutput, string StandardError)
{
    public string[] OutputLines => StandardOutput.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
}
