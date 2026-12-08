// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tests an app's password reset mail: surl-mcp serves SMTP, IMAP and HTTP, the app publishes
// its reset page with put_file and mails the link through curl-mcp's curl tool, and the test reads the
// mail over IMAP, pulls out the link and fetches it with curl-mcp's transfer tool.
// Run: dotnet run reset-link.cs -- <case>
//   right        the app mails a link to the page it published (the default)
//   wrong-token  the app's link names a token it never published
//   no-link      the app's mail has no link in it
#:package ModelContextProtocol.Core@2.4.0

using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "right";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// SMTP, IMAP and HTTP on free ports over one server's stores, serving mail for example.com.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "smtp://127.0.0.1:0", "imap://127.0.0.1:0", "http://127.0.0.1:0" },
    ["arguments"] = new[] { "--mail-domain", "example.com", "--mailbox", "app@example.com:apppass", "--mailbox", "ann@example.com:annpass" },
});
JsonElement startedServer = started.StructuredContent!.Value;
JsonElement boundUrls = startedServer.GetProperty("bound_urls");
string serverId = startedServer.GetProperty("server_id").GetString()!;
string smtpUrl = boundUrls[0].GetString()!;
string imapUrl = boundUrls[1].GetString()!;
string httpUrl = boundUrls[2].GetString()!;

await RunTheAppAsync();

// The test: the body of Ann's first message over IMAP, and the first reset link in it.
JsonElement fetched = await CurlAsync("-u", "ann@example.com:annpass", imapUrl + "INBOX;UID=1;SECTION=TEXT");
string mailBody = fetched.GetProperty("standardOutput").GetProperty("content").GetString()!;
Match resetLink = Regex.Match(mailBody, @"http://\S+/reset/\S+");
if (!resetLink.Success)
{
    Console.WriteLine("FAIL: no reset link in the mail");
    return 1;
}

Console.WriteLine($"link: {resetLink.Value}");

// Following it with transfer, with no login, as the person resetting their password would.
CallToolResult followed = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = resetLink.Value });
JsonElement page = JsonDocument.Parse(followed.Content.OfType<TextContentBlock>().Single().Text).RootElement;
int statusCode = page.GetProperty("statusCode").GetInt32();
if (statusCode != 200)
{
    Console.WriteLine($"FAIL: the link answered {statusCode}");
    return 1;
}

string pageText = page.GetProperty("body").GetProperty("content").GetString()!;
Console.Write($"{statusCode}: {pageText}");
return 0;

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

// The app: a fresh token, its reset page published under it, and a mail with the link.
async Task RunTheAppAsync()
{
    string token = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(8));
    await surl.CallToolAsync("put_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = $"/reset/{token}",
        ["text"] = "Choose a new password for ann@example.com.\n",
    });

    string link = LinkTheAppMails(token);
    File.WriteAllText("reset.eml", $"From: app@example.com\r\nTo: ann@example.com\r\nSubject: Reset your password\r\n\r\nOpen this link to choose a new password:\r\n{link}\r\n");
    JsonElement sent = await CurlAsync("-u", "app@example.com:apppass", "--mail-from", "app@example.com",
        "--mail-rcpt", "ann@example.com", "-T", "reset.eml", smtpUrl + "example.com");
    Console.WriteLine($"app sent: curl exit {sent.GetProperty("exitCode")}");
}

string LinkTheAppMails(string token)
{
    return scenario switch
    {
        "wrong-token" => $"{httpUrl}reset/0000000000000000",
        "no-link" => "",
        _ => $"{httpUrl}reset/{token}",
    };
}

// The curl tool runs curl's own arguments and answers in text that is JSON; -s keeps the progress meter out.
async Task<JsonElement> CurlAsync(params string[] arguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = arguments.Prepend("-s").ToArray() });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}
