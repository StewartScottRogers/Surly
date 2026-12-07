// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent finds mail sent to addresses nobody configured: surl-mcp runs a server with a catch-all,
// curl-mcp sends as the app would, and the agent waits for delivery, then reads the catch-all.
// Run: dotnet run stray-mail.cs [-- <case>]
//   (no argument)  two stray addresses and ann, on a server with a catch-all
//   no-catch-all   the same mail, on a server without one
//   letter-case    Ann@Example.COM
//   alias          support@example.com, an alias for ann
//   other-domain   one message to stray@ and team@example.org, a domain with no catch-all
//   envelope-only  a message to jo@example.com whose To header names ann
//   outside        one address outside every mail domain
//   twice          two catch-alls for one domain
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "catch-all";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "smtp://127.0.0.1:0" },
    ["arguments"] = BuildServerArguments(scenario),
});
JsonElement server = started.StructuredContent!.Value;
if (started.IsError == true)
{
    Console.WriteLine($"start_server: exit_code {server.GetProperty("exit_code")} ({server.GetProperty("exit_code_name")}), {server.GetProperty("lines")[0]}");
    return 1;
}

string serverId = server.GetProperty("server_id").GetString()!;
string smtpUrl = server.GetProperty("bound_urls")[0].GetString()!;
PrintStartWarnings(server);

AppMail[] mailToSend = MailToSendFor(scenario);
string lastRecipientMailbox = LastDeliveryMailboxFor(scenario);

// The app: one message file per send, uploaded with the curl tool.
int messageNumber = 0;
foreach (AppMail mail in mailToSend)
{
    messageNumber++;
    string messageFile = $"message{messageNumber}.eml";
    File.WriteAllText(Path.Combine(workingFolder, messageFile), $"From: app@example.com\r\nTo: {mail.ToHeader}\r\nSubject: Welcome\r\n\r\nYour account is ready.\r\n");
    bool wasSent = await SendAsAppAsync(curl, smtpUrl, mail.Recipients, messageFile);
    if (!wasSent)
    {
        return 1;
    }
}

// Delivery is asynchronous, and in order: once the last delivery is in, the ones before it were dealt with.
JsonElement waited = await WaitForDeliveryAsync(surl, serverId, lastRecipientMailbox);
if (!waited.TryGetProperty("event", out JsonElement delivered))
{
    Console.WriteLine($"no delivery to {lastRecipientMailbox} within 10 s");
    return 1;
}

Console.WriteLine($"wait_for_event: {delivered.GetProperty("name")}");

// The catch-all: each message and the address its To header names.
int caughtCount = 0;
foreach (long uid in await ListCatchAllUidsAsync(surl, serverId))
{
    string toHeader = await ReadToHeaderAsync(surl, serverId, uid);
    Console.WriteLine($"caught UID {uid}: {toHeader}");
    caughtCount++;
}

Console.WriteLine($"stray messages caught: {caughtCount}");
bool wereBothStraysCaught = caughtCount == 2;
return wereBothStraysCaught ? 0 : 1;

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

// SMTP on a free port; example.com with mailboxes for the app, ann and the catch-all; example.org with team's.
static List<string> BuildServerArguments(string scenario)
{
    List<string> arguments =
    [
        "--mail-domain", "example.com",
        "--mail-domain", "example.org",
        "--mailbox", "app@example.com:apppass",
        "--mailbox", "ann@example.com:annpass",
        "--mailbox", "catchall@example.com:catchpass",
        "--mailbox", "team@example.org:teampass",
        "--mail-alias", "support@example.com=ann@example.com",
    ];
    bool hasCatchAll = scenario != "no-catch-all";
    if (hasCatchAll)
    {
        arguments.AddRange(["--mail-catch-all", "example.com=catchall@example.com"]);
    }

    bool hasSecondCatchAll = scenario == "twice";
    if (hasSecondCatchAll)
    {
        arguments.AddRange(["--mail-catch-all", "example.com=ann@example.com"]);
    }

    return arguments;
}

static void PrintStartWarnings(JsonElement server)
{
    IEnumerable<JsonElement> warnings = server.GetProperty("log_lines")
        .EnumerateArray()
        .Where(line => line.GetString()!.Contains("warning"));
    foreach (JsonElement warning in warnings)
    {
        Console.WriteLine($"start_server: {warning.GetString()}");
    }
}

// What the app sends in each case: the envelope recipients and the To header.
static AppMail[] MailToSendFor(string scenario)
{
    return scenario switch
    {
        "letter-case" => [new(["Ann@Example.COM"], "Ann@Example.COM")],
        "alias" => [new(["support@example.com"], "support@example.com")],
        "other-domain" => [new(["stray@example.org", "team@example.org"], "stray@example.org, team@example.org")],
        "envelope-only" => [new(["jo@example.com"], "ann@example.com")],
        "outside" => [new(["someone@example.net"], "someone@example.net")],
        _ =>
        [
            new(["anne@example.com"], "anne@example.com"),
            new(["bob.smith@example.com"], "bob.smith@example.com"),
            new(["ann@example.com"], "ann@example.com"),
        ],
    };
}

// Whose delivery comes last.
static string LastDeliveryMailboxFor(string scenario)
{
    return scenario switch
    {
        "other-domain" => "team@example.org",
        "envelope-only" => "catchall@example.com",
        _ => "ann@example.com",
    };
}

static async Task<bool> SendAsAppAsync(McpClient curl, string smtpUrl, string[] recipients, string messageFile)
{
    List<string> arguments = ["-s", "-S", "-u", "app@example.com:apppass", "--mail-from", "app@example.com"];
    foreach (string recipient in recipients)
    {
        arguments.AddRange(["--mail-rcpt", recipient]);
    }

    arguments.AddRange(["-T", messageFile, smtpUrl + "example.com"]);
    CallToolResult sent = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = arguments.ToArray() });
    JsonElement answer = JsonDocument.Parse(sent.Content.OfType<TextContentBlock>().Single().Text).RootElement;

    int exitCode = answer.GetProperty("exitCode").GetInt32();
    string errorLine = answer.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
    string errorSuffix = errorLine == "" ? "" : $", {errorLine}";
    Console.WriteLine($"sent to {string.Join(", ", recipients)}: curl exit {exitCode}{errorSuffix}");
    return exitCode == 0;
}

static async Task<JsonElement> WaitForDeliveryAsync(McpClient surl, string serverId, string mailbox)
{
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "mail",
        ["name"] = mailbox,
        ["timeout_ms"] = 10000,
    });
    return waited.StructuredContent!.Value;
}

static async Task<long[]> ListCatchAllUidsAsync(McpClient surl, string serverId)
{
    CallToolResult listed = await surl.CallToolAsync("list_messages", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = "catchall@example.com",
        ["mailbox"] = "INBOX",
    });
    return listed.StructuredContent!.Value.GetProperty("messages")
        .EnumerateArray()
        .Select(message => message.GetProperty("uid").GetInt64())
        .ToArray();
}

static async Task<string> ReadToHeaderAsync(McpClient surl, string serverId, long uid)
{
    CallToolResult read = await surl.CallToolAsync("read_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = "catchall@example.com",
        ["mailbox"] = "INBOX",
        ["uid"] = uid,
    });
    string messageText = read.StructuredContent!.Value.GetProperty("text").GetString()!;
    return messageText
        .Split("\r\n")
        .First(header => header.StartsWith("To: "));
}

record AppMail(string[] Recipients, string ToHeader);
