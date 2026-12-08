// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent reviews every mail an app sent: surl-mcp keeps all of the domain's mail in one catch-all
// mailbox, curl-mcp's curl tool sends as the app would, and the agent reads each message back with
// list_messages and read_message and checks it has From, Date and Message-ID and no outside address.
// Run: dotnet run review-mail.cs -- <case>
//   clean     the app sends two mails that keep the rules (the default)
//   broken    the app sends one good mail and one with no Date or Message-ID and a Cc outside the domain
//   outside   the app names a recipient outside the domain in the envelope
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "clean";
const string Domain = "example.com";
const string ReviewMailbox = "review@example.com";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// SMTP for example.com; every address with no mailbox of its own lands in review@example.com.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "smtp://127.0.0.1:0" },
    ["arguments"] = new[]
    {
        "--mail-domain", Domain,
        "--mailbox", "app@example.com:apppass",
        "--mailbox", "review@example.com:reviewpass",
        "--mail-catch-all", "example.com=review@example.com",
    },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string smtpUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

await SendTheAppsMailAsync(MailsTheAppSends(scenario));

JsonElement[] messages = await ListReviewedMessagesAsync();
Console.WriteLine($"list_messages: {messages.Length} message(s)");

int failedMessageCount = 0;
foreach (JsonElement message in messages)
{
    bool keepsTheRules = await ReviewMessageAsync(message.GetProperty("uid").GetInt64());
    if (!keepsTheRules)
    {
        failedMessageCount++;
    }
}

bool hasMessages = messages.Length > 0;
bool didEveryMessagePass = failedMessageCount == 0;
return hasMessages && didEveryMessagePass ? 0 : 1;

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

// The app's run: each mail, its envelope recipient and its file in this folder.
(string Recipient, string File)[] MailsTheAppSends(string scenarioName)
{
    return scenarioName switch
    {
        "broken" => [("dan@example.com", "shipped.eml"), ("gus@example.com", "careless.eml")],
        "outside" => [("eve@elsewhere.org", "shipped.eml")],
        _ => [("dan@example.com", "shipped.eml"), ("fay@example.com", "invoice.eml")],
    };
}

async Task SendTheAppsMailAsync((string Recipient, string File)[] mails)
{
    foreach ((string recipient, string file) in mails)
    {
        JsonElement sent = await CurlAsync("-u", "app@example.com:apppass", "--mail-from", "app@example.com", "--mail-rcpt", recipient, "-T", file, smtpUrl + Domain);
        Console.WriteLine($"app sent {file} to {recipient}: curl exit {sent.GetProperty("exitCode")}");
    }
}

// The review: every message in the catch-all mailbox, oldest first.
async Task<JsonElement[]> ListReviewedMessagesAsync()
{
    CallToolResult listed = await surl.CallToolAsync("list_messages", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = ReviewMailbox,
        ["mailbox"] = "INBOX",
    });
    return [.. listed.StructuredContent!.Value.GetProperty("messages").EnumerateArray()];
}

async Task<bool> ReviewMessageAsync(long uid)
{
    CallToolResult read = await surl.CallToolAsync("read_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = ReviewMailbox,
        ["mailbox"] = "INBOX",
        ["uid"] = uid,
    });
    string messageText = read.StructuredContent!.Value.GetProperty("text").GetString()!;
    List<(string Name, string Value)> headerFields = ReadHeaderFields(messageText);
    List<string> problems = FindRuleBreaks(headerFields);

    if (problems.Count == 0)
    {
        Console.WriteLine($"UID {uid}: ok");
        return true;
    }

    string fieldNames = string.Join(", ", headerFields.Select(field => field.Name));
    Console.WriteLine($"UID {uid}: FAIL {string.Join("; ", problems)} (fields: {fieldNames})");
    return false;
}

static List<(string Name, string Value)> ReadHeaderFields(string messageText)
{
    // The header ends at the first empty line; a line that starts with white space continues the field before it.
    int headerEnd = messageText.IndexOf("\r\n\r\n", StringComparison.Ordinal);
    string unfoldedHeader = Regex.Replace(messageText[..headerEnd], @"\r\n[ \t]+", " ");
    return unfoldedHeader
        .Split("\r\n")
        .Select(line => line.Split(':', 2))
        .Select(pair => (Name: pair[0].Trim(), Value: pair[1].Trim()))
        .ToList();
}

// The rules: a From, a Date and a Message-ID field, and every address in the domain.
static List<string> FindRuleBreaks(List<(string Name, string Value)> headerFields)
{
    var problems = new List<string>();

    string[] missingFieldNames = MissingRequiredFields(headerFields);
    if (missingFieldNames.Length > 0)
    {
        problems.Add($"no {string.Join(", ", missingFieldNames)}");
    }

    problems.AddRange(OutsideAddresses(headerFields));
    return problems;
}

static string[] MissingRequiredFields(List<(string Name, string Value)> headerFields)
{
    string[] requiredFieldNames = ["From", "Date", "Message-ID"];
    return requiredFieldNames
        .Where(required => !headerFields.Any(field => field.Name.Equals(required, StringComparison.OrdinalIgnoreCase)))
        .ToArray();
}

static IEnumerable<string> OutsideAddresses(List<(string Name, string Value)> headerFields)
{
    IEnumerable<(string Name, string Value)> addressFields = headerFields
        .Where(field => field.Name is "Return-Path" or "From" or "Sender" or "Reply-To" or "To" or "Cc" or "Bcc");

    foreach ((string name, string value) in addressFields)
    {
        IEnumerable<string> outsideAddresses = Regex.Matches(value, @"[^\s<>,;""]+@[^\s<>,;""]+")
            .Select(match => match.Value)
            .Where(address => !address.EndsWith("@" + Domain, StringComparison.OrdinalIgnoreCase));

        foreach (string address in outsideAddresses)
        {
            yield return $"{name} {address} is outside {Domain}";
        }
    }
}

// The curl tool runs curl's own arguments and answers in text that is JSON; -s keeps the progress meter out.
async Task<JsonElement> CurlAsync(params string[] arguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = arguments.Prepend("-s").ToArray() });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}
