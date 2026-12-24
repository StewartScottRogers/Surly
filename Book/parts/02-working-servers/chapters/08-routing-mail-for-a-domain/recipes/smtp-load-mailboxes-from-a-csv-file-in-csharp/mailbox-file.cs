// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test fixture that writes a fresh mailbox CSV for each run, starts surl in-process with it, and
// catches the start refusal that names a bad record's line.
// Run: dotnet run mailbox-file.cs [-- outside | twice | column | missing]
//   (no argument)  forty testers and ops: load them, send, read, log in over each protocol
//   outside        a record outside every mail domain, after a blank line
//   twice          a second file that repeats tester05
//   column         a header naming a column surl does not know
//   missing        a file that is not there
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Output;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "load";

// This run's own folder, so parallel runs never share a file.
DirectoryInfo runFolder = Directory.CreateTempSubdirectory("mailboxes-");
try
{
    return await RunTestAsync(runFolder, scenario);
}
finally
{
    runFolder.Delete(recursive: true);
}

static async Task<int> RunTestAsync(DirectoryInfo runFolder, string scenario)
{
    string mailboxFile = Path.Combine(runFolder.FullName, "mailboxes.csv");
    string otherFile = Path.Combine(runFolder.FullName, "other.csv");
    File.WriteAllText(mailboxFile, MailboxFileTextFor(scenario));
    File.WriteAllText(otherFile, "address,password\ntester05@example.com,another\n");

    // The server writes its log from its own threads; every read takes the same lock its writes do.
    var serverLog = new StringWriter();
    TextWriter sharedLog = TextWriter.Synchronized(serverLog);
    var options = new SurlServerOptions
    {
        ListenUrls = { "smtp://127.0.0.1:0", "imap://127.0.0.1:0", "pop3://127.0.0.1:0" },
        RecordExchanges = true,
        Log = sharedLog,
        LogLevel = LogLevel.Verbose,
    };
    string firstMailboxFile = scenario == "missing"
        ? Path.Combine(runFolder.FullName, "missing.csv")
        : mailboxFile;
    options.MailDomains.Add("example.com");
    options.MailboxFiles.Add(firstMailboxFile);
    if (scenario == "twice")
    {
        options.MailboxFiles.Add(otherFile);
    }

    SurlServer server;
    try
    {
        server = await SurlServer.StartAsync(options);
    }
    catch (SurlServerStartException refused)
    {
        // The line names the file by its full path; print it by name so the output reads the same everywhere.
        string reason = refused.Lines[0].Replace(runFolder.FullName + Path.DirectorySeparatorChar, "");
        Console.WriteLine($"{refused.GetType().Name}: {refused.ExitCode}, {reason}");
        return 1;
    }

    await using (server)
    {
        await UseMailboxesAsync(server, serverLog, sharedLog);
    }

    return 0;
}

// Forty testers; the last ten log in over IMAP only. ops has a comma in its password, so it is quoted.
static string MailboxFileTextFor(string scenario)
{
    return scenario switch
    {
        "outside" => "address,password,protocols\nops@example.com,\"s3cret,too\",imap\n\ncarol@elsewhere.org,carolpass,\n",
        "column" => "address,pass\nann@example.com,annpass\n",
        _ => BuildTesterMailboxFile(),
    };
}

static string BuildTesterMailboxFile()
{
    var csv = new StringBuilder("address,password,protocols\n");
    for (int testerNumber = 1; testerNumber <= 40; testerNumber++)
    {
        bool isImapOnly = testerNumber > 30;
        string protocols = isImapOnly ? "imap" : "";
        csv.Append($"tester{testerNumber:00}@example.com,pass{testerNumber:00},{protocols}\n");
    }

    csv.Append("ops@example.com,\"s3cret,too\",imap\n");
    return csv.ToString();
}

static async Task UseMailboxesAsync(SurlServer server, StringWriter serverLog, TextWriter sharedLog)
{
    string smtpUrl = $"{server.BoundUrls[0]}";
    string imapUrl = $"{server.BoundUrls[1]}";
    string pop3Url = $"{server.BoundUrls[2]}";

    // tester01 mails tester02; the test waits for the delivery, then reads the subject over IMAP.
    await SendBuildReportAsync(smtpUrl);
    var tester02Delivery = new SurlEventQuery { Kind = SurlEventKind.StoreChanged, Store = StoreKind.Mail, Name = "tester02@example.com" };
    await server.WaitForEventAsync(tester02Delivery, TimeSpan.FromSeconds(10));
    string subject = await ReadAsync(imapUrl + "INBOX;UID=1;SECTION=HEADER.FIELDS%20(SUBJECT)", "tester02@example.com", "pass02");
    Console.WriteLine($"tester02 over IMAP: {subject}");

    // What the log named at start: one line per mailbox, tester31's with its protocols.
    string[] logLines = await WaitForLogLineAsync(serverLog, sharedLog, "* Mailbox tester31@example.com:");
    Console.WriteLine($"testers in the log: {logLines.Count(line => line.StartsWith("* Mailbox tester"))}");
    Console.WriteLine($"log: {logLines.Single(line => line.StartsWith("* Mailbox tester31@example.com:"))}");

    Console.WriteLine($"tester31 over POP3: {await ReadAsync(pop3Url, "tester31@example.com", "pass31")}");
    Console.WriteLine($"tester31 over IMAP: {await ReadAsync(imapUrl, "tester31@example.com", "pass31", "STATUS INBOX (MESSAGES)")}");
    Console.WriteLine($"tester02 over POP3: {await ReadAsync(pop3Url, "tester02@example.com", "pass02")}");
    Console.WriteLine($"ops over IMAP: {await ReadAsync(imapUrl, "ops@example.com", "s3cret,too", "STATUS INBOX (MESSAGES)")}");
}

static async Task SendBuildReportAsync(string smtpUrl)
{
    await using CurlClient client = CurlClient.Create();
    var request = new CurlRequest(HttpMethod.Put, smtpUrl + "ci.example.com")
    {
        Mail = new CurlMailOptions { MailFrom = "tester01@example.com", MailRecipients = ["tester02@example.com"] },
        Authentication = LoginOf("tester01@example.com", "pass01"),
        Body = "From: tester01@example.com\r\nTo: tester02@example.com\r\nSubject: Build 812 passed\r\n\r\nAll 40 suites passed.\r\n"u8.ToArray(),
    };
    await client.SendAsync(request, CancellationToken.None);
}

// Reads the log every 100 ms, at most 100 times, until a line starts with the prefix.
static async Task<string[]> WaitForLogLineAsync(StringWriter serverLog, TextWriter sharedLog, string linePrefix)
{
    string[] logLines = [];
    for (int attempt = 0; attempt < 100; attempt++)
    {
        if (attempt > 0)
        {
            await Task.Delay(100);
        }

        lock (sharedLog)
        {
            logLines = serverLog.ToString().Split('\n').Select(line => line.TrimEnd()).ToArray();
        }

        bool hasPrefixLine = logLines.Any(line => line.StartsWith(linePrefix));
        if (hasPrefixLine)
        {
            break;
        }
    }

    return logLines;
}

static CurlAuthenticationOptions LoginOf(string userName, string password)
{
    return new CurlAuthenticationOptions { UserName = userName, Password = password };
}

// One read on a fresh client: the body, or the CurlException's code.
static async Task<string> ReadAsync(string url, string userName, string password, string? imapCommand = null)
{
    await using CurlClient client = CurlClient.Create();
    var request = new CurlRequest(HttpMethod.Get, url)
    {
        Authentication = LoginOf(userName, password),
        CustomRequest = imapCommand,
    };
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string answer = await new StreamReader(body).ReadToEndAsync();
        return answer.Trim();
    }
    catch (CurlException refused)
    {
        return $"CurlException {refused.Code} ({(int)refused.Code}): {refused.Message}";
    }
}
