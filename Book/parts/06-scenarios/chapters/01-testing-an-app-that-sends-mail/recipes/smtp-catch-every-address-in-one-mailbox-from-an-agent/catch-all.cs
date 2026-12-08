// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent stands up a catch-all with surl-mcp, mails generated addresses with curl-mcp's curl tool
// as the app would, and counts the catch-all over POP3 and in the store.
// Run: dotnet run catch-all.cs -- <case>
//   catch-all     three generated addresses, one mail each (the default)
//   no-catch-all  the same, on a server with no catch-all
//   other-domain  one mail to an address outside the mail domain
//   no-domain     a catch-all with no --mail-domain
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "catch-all";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// SMTP and POP3 on free ports, example.com, a mailbox for the app and one for the catch-all.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "smtp://127.0.0.1:0", "pop3://127.0.0.1:0" },
    ["arguments"] = ServerArgumentsFor(scenario),
});
JsonElement startedServer = started.StructuredContent!.Value;
if (started.IsError == true)
{
    JsonElement exitCode = startedServer.GetProperty("exit_code");
    JsonElement exitCodeName = startedServer.GetProperty("exit_code_name");
    Console.WriteLine($"start_server: exit_code {exitCode} ({exitCodeName}), {startedServer.GetProperty("lines")[0]}");
    return 1;
}

string serverId = startedServer.GetProperty("server_id").GetString()!;
string smtpUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
string pop3Url = startedServer.GetProperty("bound_urls")[1].GetString()!;

// The app: one mail to each address it made up.
string[] addresses = scenario == "other-domain"
    ? ["user-1@example.org"]
    : ["user-1@example.com", "user-2@example.com", "user-3@example.com"];
foreach (string address in addresses)
{
    await SendInvitationToAsync(address);
}

// The test: the catch-all's POP3 list, one line per message.
JsonElement listed = await CurlAsync("-u", "catchall@example.com:catchpass", pop3Url);
string scanListing = listed.GetProperty("standardOutput").GetProperty("content").GetString()!;
int caughtCount = scanListing.Split("\r\n", StringSplitOptions.RemoveEmptyEntries).Length;
Console.WriteLine($"caught over POP3: {caughtCount}");

await PrintTheCountInTheStoreAsync();

bool wasEveryAddressCaught = caughtCount == addresses.Length;
return wasEveryAddressCaught ? 0 : 1;

// With no-domain the server gets no mailboxes at all; every case but no-catch-all asks for the catch-all.
List<string> ServerArgumentsFor(string scenarioName)
{
    List<string> serverArguments = [];
    if (scenarioName != "no-domain")
    {
        serverArguments.AddRange([
            "--mail-domain", "example.com",
            "--mailbox", "app@example.com:apppass",
            "--mailbox", "catchall@example.com:catchpass",
        ]);
    }

    if (scenarioName != "no-catch-all")
    {
        serverArguments.AddRange(["--mail-catch-all", "example.com=catchall@example.com"]);
    }

    return serverArguments;
}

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

async Task SendInvitationToAsync(string address)
{
    JsonElement sent = await CurlAsync(
        "--crlf",
        "-u", "app@example.com:apppass",
        "--mail-from", "app@example.com",
        "--mail-rcpt", address,
        "-T", "invite.eml",
        smtpUrl + "example.com");
    string curlError = sent.GetProperty("standardError").GetProperty("content").GetString()!.TrimEnd();
    string errorSuffix = curlError == "" ? "" : $", {curlError}";
    Console.WriteLine($"sent to {address}: curl exit {sent.GetProperty("exitCode")}{errorSuffix}");
}

// The same count from the store, with no client.
async Task PrintTheCountInTheStoreAsync()
{
    CallToolResult listedMailboxes = await surl.CallToolAsync("list_mailboxes", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = "catchall@example.com",
    });
    JsonElement inbox = listedMailboxes.StructuredContent!.Value.GetProperty("mailboxes")[0];
    Console.WriteLine($"list_mailboxes: {inbox.GetProperty("message_count")} messages");
}

// The curl tool runs curl's own arguments and answers in text that is JSON; -s -S keeps only errors.
async Task<JsonElement> CurlAsync(params string[] arguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = arguments.Prepend("-S").Prepend("-s").ToArray(),
    });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}
