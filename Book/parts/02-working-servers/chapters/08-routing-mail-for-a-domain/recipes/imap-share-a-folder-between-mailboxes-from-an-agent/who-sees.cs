// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent checks who sees a shared folder: surl-mcp runs an IMAP server that shares team with Ann
// and Bob, and the agent logs in as each mailbox in turn with curl-mcp's curl tool and reports
// whether the folder is listed and what it holds.
// Run: dotnet run who-sees.cs [-- <case>]
//   (no argument)  Ann appends the rota to team, then each mailbox in turn lists and counts it
//   store          the mailboxes list_mailboxes names for each owner
//   read           Carol tries to read team's first message
//   typo           a member's address misspelt in start_server's arguments
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "who";
bool shouldMisspellBob = scenario == "typo";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

CallToolResult started = await StartSharingServerAsync(surl, shouldMisspellBob);
if (started.IsError == true)
{
    JsonElement refusal = started.StructuredContent!.Value;
    int exitCode = refusal.GetProperty("exit_code").GetInt32();
    string reason = refusal.GetProperty("lines")[0].GetString()!;
    Console.WriteLine($"start_server refused: exit_code {exitCode}, {reason}");
    return 2;
}

JsonElement server = started.StructuredContent!.Value;
string serverId = server.GetProperty("server_id").GetString()!;
string imapUrl = server.GetProperty("bound_urls")[0].GetString()!;
string[] mailboxOwners = ["ann", "bob", "carol"];

switch (scenario)
{
    case "store":
        await PrintStoredMailboxesAsync(surl, serverId, mailboxOwners);
        return 0;
    case "read":
        CurlAnswer carolRead = await RunCurlAsync(curl, "-sS", "-u", "carol@example.com:carolpass", imapUrl + "Shared/team;UID=1");
        Console.WriteLine($"carol reads team: exit {carolRead.ExitCode}, {carolRead.StandardError.Trim()}");
        return 1;
}

// Ann puts the rota in the folder: an IMAP APPEND.
await RunCurlAsync(curl, "-sS", "-u", "ann@example.com:annpass", "-T", "rota.eml", imapUrl + "Shared/team");

// Each mailbox in turn: is the folder in its LIST, and what does STATUS say of it?
foreach (string owner in mailboxOwners)
{
    string folderReport = await DescribeTeamFolderAsSeenByAsync(curl, imapUrl, owner);
    Console.WriteLine($"{owner}: {folderReport}");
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

// IMAP for example.com: three mailboxes, and the folder team shared by Ann and Bob.
static async Task<CallToolResult> StartSharingServerAsync(McpClient surl, bool shouldMisspellBob)
{
    string bobMember = shouldMisspellBob ? "bobb@example.com" : "bob@example.com";
    return await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "imap://127.0.0.1:0" },
        ["arguments"] = new[]
        {
            "--mail-domain", "example.com",
            "--mailbox", "ann@example.com:annpass",
            "--mailbox", "bob@example.com:bobpass",
            "--mailbox", "carol@example.com:carolpass",
            "--shared-folder", $"team=ann@example.com,{bobMember}",
        },
    });
}

static async Task PrintStoredMailboxesAsync(McpClient surl, string serverId, string[] mailboxOwners)
{
    foreach (string owner in mailboxOwners)
    {
        CallToolResult listed = await surl.CallToolAsync("list_mailboxes", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["owner"] = $"{owner}@example.com",
        });
        IEnumerable<string?> mailboxNames = listed.StructuredContent!.Value.GetProperty("mailboxes")
            .EnumerateArray()
            .Select(mailbox => mailbox.GetProperty("name").GetString());
        Console.WriteLine($"{owner}: {string.Join(", ", mailboxNames)}");
    }
}

static async Task<string> DescribeTeamFolderAsSeenByAsync(McpClient curl, string imapUrl, string owner)
{
    string login = $"{owner}@example.com:{owner}pass";
    CurlAnswer listing = await RunCurlAsync(curl, "-sS", "-u", login, imapUrl);
    bool isTeamListed = listing.StandardOutput
        .Split('\n')
        .Any(line => line.TrimEnd('\r').EndsWith(" Shared/team"));
    CurlAnswer status = await RunCurlAsync(curl, "-sS", "-u", login, "-X", "STATUS Shared/team (MESSAGES)", imapUrl);

    string listedText = isTeamListed ? "listed" : "not listed";
    string statusText = status.ExitCode == 0
        ? status.StandardOutput.Trim()
        : $"refused, curl exit {status.ExitCode}";
    return $"{listedText}, STATUS {statusText}";
}

// The curl tool: curl's own arguments; answers exitCode, standardOutput and standardError as JSON.
static async Task<CurlAnswer> RunCurlAsync(McpClient curl, params string[] arguments)
{
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = arguments });
    string answerText = ran.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    JsonElement root = answer.RootElement;
    return new CurlAnswer(
        root.GetProperty("exitCode").GetInt32(),
        root.GetProperty("standardOutput").GetProperty("content").GetString() ?? "",
        root.GetProperty("standardError").GetProperty("content").GetString() ?? "");
}

record CurlAnswer(int ExitCode, string StandardOutput, string StandardError);
