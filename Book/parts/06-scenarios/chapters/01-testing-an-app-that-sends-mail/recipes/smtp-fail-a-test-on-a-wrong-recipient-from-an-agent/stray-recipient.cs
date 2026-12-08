// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs a mail server for example.com with surl-mcp that refuses every other recipient,
// sends as the app with curl-mcp's curl tool, and reads what the server answered and stored.
// Run: dotnet run stray-recipient.cs -- <case>
//   stray       the app mails carol@elsewhere.org (the default)
//   own-domain  the app mails ann@example.com
//   seed        the agent seeds mail for carol@elsewhere.org itself
//   no-domain   the app mails carol@elsewhere.org, and the server has no mail domain
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "stray";
bool hasMailDomain = scenario != "no-domain";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// SMTP on a free port: mail for example.com only, with the app's mailbox and ann's.
string[] serverArguments = hasMailDomain
    ? ["--mail-domain", "example.com", "--mailbox", "app@example.com:apppass", "--mailbox", "ann@example.com:annpass"]
    : ["--user", "app@example.com:apppass"];
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "smtp://127.0.0.1:0" },
    ["arguments"] = serverArguments,
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string smtpUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

if (scenario == "seed")
{
    return await SeedMailForCarolAsync();
}

// The app: logged in, sending welcome.eml from this folder to the recipient the scenario chooses.
string recipient = scenario == "own-domain" ? "ann@example.com" : "carol@elsewhere.org";
CallToolResult sendResult = await curl.CallToolAsync("curl", new Dictionary<string, object?>
{
    ["args"] = new[] { "-s", "-S", "--crlf", "-u", "app@example.com:apppass", "--mail-from", "app@example.com", "--mail-rcpt", recipient, "-T", "welcome.eml", smtpUrl + "example.com" },
});
bool wasSendRefused = sendResult.IsError is true;
using JsonDocument answer = JsonDocument.Parse(sendResult.Content.OfType<TextContentBlock>().Single().Text);
JsonElement curlAnswer = answer.RootElement;
string standardError = curlAnswer.GetProperty("standardError").GetProperty("content").GetString()!.TrimEnd();
string errorNote = standardError == "" ? "" : $", {standardError}";
Console.WriteLine($"curl to {recipient}: exit {curlAnswer.GetProperty("exitCode")}, tool error {YesOrNo(wasSendRefused)}{errorNote}");

(string recipientCommand, string serverReply) = await RecipientCommandAndReplyAsync();
Console.WriteLine($"get_exchanges: {recipientCommand} -> {serverReply}");

// What the server stored for ann, read with no client.
if (hasMailDomain)
{
    CallToolResult mailboxes = await surl.CallToolAsync("list_mailboxes", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = "ann@example.com",
    });
    JsonElement inbox = mailboxes.StructuredContent!.Value.GetProperty("mailboxes")[0];
    Console.WriteLine($"list_mailboxes ann@example.com: message_count {inbox.GetProperty("message_count")}");
}

return wasSendRefused ? 1 : 0;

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

string YesOrNo(bool answerIsYes)
{
    return answerIsYes ? "yes" : "no";
}

// seed_mail delivers as SMTP would, so the mail domain applies to it too.
async Task<int> SeedMailForCarolAsync()
{
    CallToolResult seeded = await surl.CallToolAsync("seed_mail", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["to"] = "carol@elsewhere.org",
        ["message"] = "Subject: Welcome\r\n\r\nThanks for signing up.\r\n",
    });
    bool wasSeedRefused = seeded.IsError is true;
    string toolText = seeded.Content.OfType<TextContentBlock>().Single().Text;
    Console.WriteLine($"seed_mail: tool error {YesOrNo(wasSeedRefused)}, {toolText}");
    return wasSeedRefused ? 1 : 0;
}

// What the server answered RCPT TO, byte for byte as recorded. The record of the exchange can lag
// curl's answer a moment, so the agent reads it again until it holds the reply, for at most 10 s.
async Task<(string Command, string Reply)> RecipientCommandAndReplyAsync()
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    JsonElement[] chunks = await RecordedSmtpChunksAsync();
    int commandIndex = RecipientCommandIndex(chunks);
    while (!HasReplyAfter(commandIndex, chunks) && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
        chunks = await RecordedSmtpChunksAsync();
        commandIndex = RecipientCommandIndex(chunks);
    }

    string command = ChunkText(chunks[commandIndex]);
    string reply = ChunkText(chunks[commandIndex + 1]);
    return (command, reply);
}

int RecipientCommandIndex(JsonElement[] chunks)
{
    return Array.FindIndex(chunks, chunk => chunk.GetProperty("data").GetString()!.StartsWith("RCPT TO:"));
}

bool HasReplyAfter(int commandIndex, JsonElement[] chunks)
{
    return commandIndex >= 0 && commandIndex + 1 < chunks.Length;
}

string ChunkText(JsonElement chunk)
{
    return chunk.GetProperty("data").GetString()!.TrimEnd();
}

// The chunks of the server's first SMTP exchange, or none while it has not recorded one.
async Task<JsonElement[]> RecordedSmtpChunksAsync()
{
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["scheme"] = "smtp",
    });
    JsonElement exchanges = recorded.StructuredContent!.Value.GetProperty("exchanges");
    if (exchanges.GetArrayLength() == 0)
    {
        return [];
    }

    return exchanges[0]
        .GetProperty("chunks")
        .EnumerateArray()
        .Select(chunk => chunk.Clone())
        .ToArray();
}
