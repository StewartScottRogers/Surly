// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tests that mail survives a restart: surl-mcp runs a mail server whose --directory keeps the
// store on disk, curl-mcp's curl tool delivers over SMTP, stop_server and a second start_server on the
// same folder restart it, and the message tools read the same message.
// Run: dotnet run keep-mail.cs -- <case>
//   restart   deliver, stop, start again, read the message (the default)
//   on-disk   the folder's files, while the server runs and after it stops
//   uid       the next message, after the restart
//   seen      a flag set by a fetch before the restart
//   twice     two restarts, with a message in between
//   in-use    a second server on the folder while the first runs
//   memory    the same test with no --directory
//   validity  the mailbox's UIDVALIDITY and next UID, before and after the restart
//   refused   a --directory outside the root, and one that does not exist
#:package ModelContextProtocol.Core@2.4.0

using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string caseName = args.Length > 0 ? args[0] : "restart";
bool shouldKeepMail = caseName != "memory";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. The mail store goes in
// a folder of its own under it, made for this case and removed at the end.
string workingFolder = Directory.GetCurrentDirectory();
string stateFolder = Path.Combine(workingFolder, "state-" + caseName);
string lockFile = Path.Combine(stateFolder, ".surl", "lock");
string indexFile = Path.Combine(stateFolder, ".surl", "mail", "index");
Directory.CreateDirectory(stateFolder);

try
{
    await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
    await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

    MailServer server = await StartMailServerAsync();
    await DeliverAsync(server, "Order 1042 has shipped");

    switch (caseName)
    {
        case "on-disk":
            await ShowFilesWhileRunningAndAfterAsync(server);
            break;
        case "in-use":
            await TrySecondServerOnTheFolderAsync(server);
            break;
        case "validity":
            await CompareStatusBeforeAndAfterRestartAsync(server);
            break;
        case "refused":
            await TryRefusedFoldersAsync(server);
            break;
        case "seen":
            await FollowSeenFlagAcrossRestartAsync(server);
            break;
        default:
            await RestartAndReportAsync(server);
            break;
    }

    return 0;

    async Task ShowFilesWhileRunningAndAfterAsync(MailServer running)
    {
        Console.WriteLine($"running: lock {File.Exists(lockFile)}, index {File.Exists(indexFile)}");
        await StopAsync(running);
        Console.WriteLine($"stopped: lock {File.Exists(lockFile)}, index {File.Exists(indexFile)}");
    }

    async Task TrySecondServerOnTheFolderAsync(MailServer running)
    {
        CallToolResult second = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
        {
            ["listen_urls"] = new[] { "smtp://127.0.0.1:0" },
            ["arguments"] = CreateServerArguments(keepsMail: true),
        });
        bool wasRefused = second.IsError == true;
        if (!wasRefused)
        {
            Console.WriteLine("second server: started");
            await StopAsync(running);
            return;
        }

        JsonElement refused = second.StructuredContent!.Value;
        // The message holds the folder's path, which differs from one machine to the next.
        bool isInUse = refused.GetProperty("lines")[0].GetString()!.Contains("is in use by another surl process");
        Console.WriteLine($"second server: {refused.GetProperty("exit_code")} {refused.GetProperty("exit_code_name")}, in use: {isInUse}");
        await StopAsync(running);
    }

    async Task CompareStatusBeforeAndAfterRestartAsync(MailServer running)
    {
        string statusBefore = await ReadInboxStatusAsync(running);
        await StopAsync(running);

        MailServer restarted = await StartMailServerAsync();
        string statusAfter = await ReadInboxStatusAsync(restarted);
        string nextUid = Regex.Match(statusAfter, @"UIDNEXT (\d+)").Groups[1].Value;
        Console.WriteLine($"next UID after the restart: {nextUid}");
        string validityBefore = Regex.Match(statusBefore, @"UIDVALIDITY (\d+)").Value;
        string validityAfter = Regex.Match(statusAfter, @"UIDVALIDITY (\d+)").Value;
        Console.WriteLine($"UIDVALIDITY unchanged: {validityBefore == validityAfter}");
        await StopAsync(restarted);
    }

    async Task TryRefusedFoldersAsync(MailServer running)
    {
        await StopAsync(running);

        string outsideTheRoot = Path.GetDirectoryName(workingFolder)!;
        CallToolResult outside = await StartOnFolderAsync(outsideTheRoot);
        bool isRefusedAsOutside = outside.IsError == true
            && outside.StructuredContent!.Value.GetProperty("refused").GetString()!.Contains("not inside the root");
        Console.WriteLine($"outside the root: refused {isRefusedAsOutside}");

        CallToolResult missing = await StartOnFolderAsync(Path.Combine(stateFolder, "nosuch"));
        JsonElement failure = missing.StructuredContent!.Value;
        Console.WriteLine($"missing folder: {failure.GetProperty("exit_code")} {failure.GetProperty("exit_code_name")}");
    }

    async Task FollowSeenFlagAcrossRestartAsync(MailServer running)
    {
        // curl fetches with a plain UID FETCH, which sets \Seen; the store keeps the flag.
        Console.WriteLine($"unseen before the fetch: {await CountUnseenAsync(running)}");
        await RunCurlAsync("-u", "ann@example.com:annpass", running.ImapUrl + "INBOX;UID=1");
        Console.WriteLine($"unseen after the fetch: {await CountUnseenAsync(running)}");
        await StopAsync(running);

        MailServer restarted = await StartMailServerAsync();
        Console.WriteLine($"unseen after the restart: {await CountUnseenAsync(restarted)}");
        await StopAsync(restarted);
    }

    async Task RestartAndReportAsync(MailServer running)
    {
        bool shouldSendAnother = caseName is "uid" or "twice";
        bool shouldRestartTwice = caseName == "twice";

        await StopAsync(running);
        MailServer restarted = await StartMailServerAsync();
        await ReportInboxAsync(restarted, "after the restart");
        if (shouldSendAnother)
        {
            await DeliverAsync(restarted, "Order 1043 has shipped");
            await ReportInboxAsync(restarted, "after the next message");
        }

        if (!shouldRestartTwice)
        {
            await StopAsync(restarted);
            return;
        }

        await StopAsync(restarted);
        MailServer restartedAgain = await StartMailServerAsync();
        await ReportInboxAsync(restartedAgain, "after the second restart");
        await StopAsync(restartedAgain);
    }

    // The same options every time; the directory is what is kept.
    List<string> CreateServerArguments(bool keepsMail)
    {
        var serverArguments = new List<string>
        {
            "--mail-domain", "example.com",
            "--mailbox", "shop@example.com:shoppass",
            "--mailbox", "ann@example.com:annpass",
        };
        if (keepsMail)
        {
            serverArguments.AddRange(["--directory", stateFolder]);
        }

        return serverArguments;
    }

    async Task<MailServer> StartMailServerAsync()
    {
        CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
        {
            ["listen_urls"] = new[] { "smtp://127.0.0.1:0", "imap://127.0.0.1:0" },
            ["arguments"] = CreateServerArguments(shouldKeepMail),
        });
        JsonElement server = started.StructuredContent!.Value;
        JsonElement boundUrls = server.GetProperty("bound_urls");
        return new MailServer(
            Id: server.GetProperty("server_id").GetString()!,
            SmtpUrl: boundUrls[0].GetString()!,
            ImapUrl: boundUrls[1].GetString()!);
    }

    Task StopAsync(MailServer running)
    {
        return surl.CallToolAsync("stop_server", new Dictionary<string, object?> { ["server_id"] = running.Id }).AsTask();
    }

    Task<CallToolResult> StartOnFolderAsync(string folder)
    {
        return surl.CallToolAsync("start_server", new Dictionary<string, object?>
        {
            ["listen_urls"] = new[] { "smtp://127.0.0.1:0" },
            ["arguments"] = new[] { "--directory", folder },
        }).AsTask();
    }

    // One mail from the shop to Ann; delivery is asynchronous, so wait for its store_changed event, with a bound.
    async Task DeliverAsync(MailServer running, string subject)
    {
        string order = $"From: shop@example.com\r\nTo: ann@example.com\r\nSubject: {subject}\r\n\r\nYour order is on its way.\r\n";
        File.WriteAllText(Path.Combine(workingFolder, "order.eml"), order, Encoding.ASCII);
        JsonElement sent = await RunCurlAsync("--crlf", "-u", "shop@example.com:shoppass", "--mail-from", "shop@example.com",
            "--mail-rcpt", "ann@example.com", "-T", "order.eml", running.SmtpUrl + "example.com");

        CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
        {
            ["server_id"] = running.Id,
            ["kinds"] = new[] { "store_changed" },
            ["store"] = "mail",
            ["timeout_ms"] = 10000,
        });
        JsonElement answer = waited.StructuredContent!.Value;
        if (answer.TryGetProperty("timed_out", out _))
        {
            throw new TimeoutException("no delivery within 10 s");
        }

        string deliveredTo = answer.GetProperty("event").GetProperty("name").GetString()!;
        Console.WriteLine($"curl exit {sent.GetProperty("exitCode")}, delivered {deliveredTo}");
    }

    // What Ann's INBOX holds, read with surl-mcp's message tools: each message's UID and subject.
    async Task ReportInboxAsync(MailServer running, string when)
    {
        CallToolResult listed = await surl.CallToolAsync("list_messages", new Dictionary<string, object?>
        {
            ["server_id"] = running.Id,
            ["owner"] = "ann@example.com",
            ["mailbox"] = "INBOX",
        });
        var messageLines = new List<string>();
        foreach (JsonElement message in listed.StructuredContent!.Value.GetProperty("messages").EnumerateArray())
        {
            long uid = message.GetProperty("uid").GetInt64();
            string subject = ReadSubject(await ReadMessageTextAsync(running, uid));
            messageLines.Add($"UID {uid} {subject}");
        }

        string report = $"{when}: {messageLines.Count} message(s)";
        if (messageLines.Count > 0)
        {
            report += ": " + string.Join(", ", messageLines);
        }

        Console.WriteLine(report);
    }

    async Task<string> ReadMessageTextAsync(MailServer running, long uid)
    {
        CallToolResult read = await surl.CallToolAsync("read_message", new Dictionary<string, object?>
        {
            ["server_id"] = running.Id,
            ["owner"] = "ann@example.com",
            ["mailbox"] = "INBOX",
            ["uid"] = uid,
        });
        return read.StructuredContent!.Value.GetProperty("text").GetString()!;
    }

    async Task<string> ReadInboxStatusAsync(MailServer running)
    {
        JsonElement answer = await RunCurlAsync("-u", "ann@example.com:annpass", "-X", "STATUS INBOX (UIDVALIDITY UIDNEXT)", running.ImapUrl);
        return answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    }

    async Task<int> CountUnseenAsync(MailServer running)
    {
        CallToolResult listed = await surl.CallToolAsync("list_mailboxes", new Dictionary<string, object?>
        {
            ["server_id"] = running.Id,
            ["owner"] = "ann@example.com",
        });
        JsonElement inbox = listed.StructuredContent!.Value
            .GetProperty("mailboxes")
            .EnumerateArray()
            .Single(mailbox => mailbox.GetProperty("name").GetString() == "INBOX");
        return inbox.GetProperty("unseen_count").GetInt32();
    }

    // The curl tool runs curl's own arguments and answers in text that is JSON; -s keeps the progress meter out.
    async Task<JsonElement> RunCurlAsync(params string[] curlArguments)
    {
        string[] quietArguments = curlArguments.Prepend("-s").ToArray();
        CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = quietArguments });
        string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
        return JsonDocument.Parse(answerText).RootElement.Clone();
    }
}
finally
{
    Directory.Delete(stateFolder, true);
    File.Delete(Path.Combine(workingFolder, "order.eml"));
}

static async Task<McpClient> StartHostAsync(string command, string rootVariable, string root)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = root },
    });
    return await McpClient.CreateAsync(transport);
}

static string ReadSubject(string messageText)
{
    string subjectLine = messageText
        .Split("\r\n")
        .First(line => line.StartsWith("Subject: "));
    return subjectLine["Subject: ".Length..];
}

record MailServer(string Id, string SmtpUrl, string ImapUrl);
