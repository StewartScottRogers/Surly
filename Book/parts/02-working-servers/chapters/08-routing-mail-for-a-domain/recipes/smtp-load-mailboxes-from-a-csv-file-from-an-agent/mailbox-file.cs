// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent writes a mailbox CSV into its folder, starts surl-mcp from it, reads the record the refusal
// names, fixes that line and starts again; then it uses the mailboxes through curl-mcp's curl tool.
// Run: dotnet run mailbox-file.cs [-- twice | column | missing | outside]
//   (no argument)  forty testers, ops, and one bad record: refuse, fix, start, send, read, log in
//   twice          a second file that repeats tester05
//   column         a header naming a column surl does not know
//   missing        a file that is not there
//   outside        a file named outside the folder surl-mcp is confined to
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "fix";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

List<string> mailboxRecords = BuildMailboxRecords();
string mailboxFileText = scenario == "column"
    ? "address,pass\nann@example.com,annpass\n"
    : JoinRecords(mailboxRecords);
File.WriteAllText("mailboxes.csv", mailboxFileText);
File.WriteAllText("other.csv", "address,password\ntester05@example.com,another\n");

var serverArguments = new List<string> { "-v", "--mail-domain", "example.com", "--mailbox-file", MailboxFileFor(scenario) };
if (scenario == "twice")
{
    // Fixed first, so the only mistake is the repeat.
    mailboxRecords[^1] = "carol@example.com,carolpass,";
    File.WriteAllText("mailboxes.csv", JoinRecords(mailboxRecords));
    serverArguments.AddRange(["--mailbox-file", "other.csv"]);
}

CallToolResult started = await StartServerAsync(surl, serverArguments);
if (scenario != "fix")
{
    return 1;
}

// The agent reads the line number and the address from the refusal, and fixes that record.
string refusalLine = started.StructuredContent!.Value.GetProperty("lines")[0].GetString()!;
Match badRecord = Regex.Match(refusalLine, @"line (\d+): mailbox (\S+)@\S+ is not in any --mail-domain");
int lineNumber = int.Parse(badRecord.Groups[1].Value);
int recordIndex = lineNumber - 1;
mailboxRecords[recordIndex] = mailboxRecords[recordIndex].Replace("@elsewhere.org", "@example.com");
File.WriteAllText("mailboxes.csv", JoinRecords(mailboxRecords));
Console.WriteLine($"fixed line {lineNumber}: {mailboxRecords[recordIndex]}");

started = await StartServerAsync(surl, serverArguments);
JsonElement server = started.StructuredContent!.Value;
string serverId = server.GetProperty("server_id").GetString()!;
string smtpUrl = server.GetProperty("bound_urls")[0].GetString()!;
string imapUrl = server.GetProperty("bound_urls")[1].GetString()!;
string pop3Url = server.GetProperty("bound_urls")[2].GetString()!;
PrintTesterLogLines(server);

// tester01 mails tester02; the agent waits for the delivery, then reads the subject over IMAP.
await RunCurlAsync(curl, "-u", "tester01@example.com:pass01", "--mail-from", "tester01@example.com", "--mail-rcpt", "tester02@example.com", "-T", "note.eml", smtpUrl + "ci.example.com");
await WaitForDeliveryAsync(surl, serverId, "tester02@example.com");
JsonElement subject = await RunCurlAsync(curl, "-u", "tester02@example.com:pass02", imapUrl + "INBOX;UID=1;SECTION=HEADER.FIELDS%20(SUBJECT)");
Console.WriteLine($"tester02 over IMAP: {StandardOutputOf(subject)}");

JsonElement refused = await RunCurlAsync(curl, "-u", "tester31@example.com:pass31", pop3Url);
string refusalText = refused.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
Console.WriteLine($"tester31 over POP3: exitCode {refused.GetProperty("exitCode")}, {refusalText}");
JsonElement tester31Status = await RunCurlAsync(curl, "-u", "tester31@example.com:pass31", "-X", "STATUS INBOX (MESSAGES)", imapUrl);
Console.WriteLine($"tester31 over IMAP: {StandardOutputOf(tester31Status)}");
JsonElement tester02Listing = await RunCurlAsync(curl, "-u", "tester02@example.com:pass02", pop3Url);
Console.WriteLine($"tester02 over POP3: {StandardOutputOf(tester02Listing)}");
JsonElement opsStatus = await RunCurlAsync(curl, "-u", "ops@example.com:s3cret,too", "-X", "STATUS INBOX (MESSAGES)", imapUrl);
Console.WriteLine($"ops over IMAP: {StandardOutputOf(opsStatus)}");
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

// The file the agent writes: forty testers (the last ten IMAP only), ops with a quoted password,
// a blank line, and a record for carol in a domain the server does not serve.
static List<string> BuildMailboxRecords()
{
    var records = new List<string> { "address,password,protocols" };
    for (int testerNumber = 1; testerNumber <= 40; testerNumber++)
    {
        bool isImapOnly = testerNumber > 30;
        string protocols = isImapOnly ? "imap" : "";
        records.Add($"tester{testerNumber:00}@example.com,pass{testerNumber:00},{protocols}");
    }

    records.AddRange(["ops@example.com,\"s3cret,too\",imap", "", "carol@elsewhere.org,carolpass,"]);
    return records;
}

static string JoinRecords(List<string> records)
{
    return string.Join("\n", records) + "\n";
}

static string MailboxFileFor(string scenario)
{
    return scenario switch
    {
        "missing" => "missing.csv",
        "outside" => "../mailboxes.csv",
        _ => "mailboxes.csv",
    };
}

// start_server with the same arguments each time; a refusal is printed as the agent reads it.
static async Task<CallToolResult> StartServerAsync(McpClient surl, List<string> serverArguments)
{
    CallToolResult result = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "smtp://127.0.0.1:0", "imap://127.0.0.1:0", "pop3://127.0.0.1:0" },
        ["arguments"] = serverArguments.ToArray(),
    });
    if (result.IsError == true)
    {
        Console.WriteLine(DescribeStartRefusal(result.StructuredContent!.Value));
    }

    return result;
}

// surl's own refusal carries an exit code; a file outside the folder is refused by surl-mcp before surl runs.
static string DescribeStartRefusal(JsonElement refusal)
{
    bool hasExitCode = refusal.TryGetProperty("exit_code", out JsonElement exitCode);
    if (!hasExitCode)
    {
        return $"start_server: tool error, {refusal.GetProperty("refused").GetString()}";
    }

    string exitCodeName = refusal.GetProperty("exit_code_name").GetString()!;
    string reason = refusal.GetProperty("lines")[0].GetString()!;
    return $"start_server: tool error, exit_code {exitCode} ({exitCodeName}), {reason}";
}

static void PrintTesterLogLines(JsonElement server)
{
    string[] logLines = server.GetProperty("log_lines")
        .EnumerateArray()
        .Select(line => line.GetString()!)
        .ToArray();
    int testerCount = logLines.Count(line => line.StartsWith("* Mailbox tester"));
    string tester31Line = logLines.Single(line => line.StartsWith("* Mailbox tester31@example.com:"));
    Console.WriteLine($"testers in log_lines: {testerCount}");
    Console.WriteLine($"log: {tester31Line}");
}

static async Task WaitForDeliveryAsync(McpClient surl, string serverId, string mailbox)
{
    await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "mail",
        ["name"] = mailbox,
        ["timeout_ms"] = 10000,
    });
}

static string StandardOutputOf(JsonElement answer)
{
    return answer.GetProperty("standardOutput").GetProperty("content").GetString()!.Trim();
}

// The curl tool runs curl's own arguments and answers in text that is JSON; -s -S keeps only errors.
static async Task<JsonElement> RunCurlAsync(McpClient curl, params string[] curlArguments)
{
    string[] quietArguments = ["-s", "-S", .. curlArguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = quietArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}
