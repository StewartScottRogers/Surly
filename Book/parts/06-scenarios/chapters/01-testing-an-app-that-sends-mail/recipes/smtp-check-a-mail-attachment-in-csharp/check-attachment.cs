// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of an app's report mail: the app attaches report.csv with SmtpClient and sends it to an
// in-process Surl server; the test fetches the attachment's part over IMAP with Curl.Api, decodes
// it and compares its bytes with the report.
// Run: dotnet run check-attachment.cs [-- <case>]
//   (no argument)  the app attaches today's report; the test passes
//   old-report     the app attaches last week's report
//   no-attachment  the app forgets the attachment
//   no-plaintext   the server keeps its default, no password in clear without TLS
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Net;
using System.Net.Mail;
using Curl.Api;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "right";
byte[] todaysReport = "date,builds,failures\n2026-11-17,44,2\n2026-11-18,41,0\n2026-11-19,42,3\n2026-11-20,40,1\n"u8.ToArray();
byte[] lastWeeksReport = "date,builds,failures\n2026-11-17,44,2\n2026-11-18,41,0\n2026-11-19,42,3\n"u8.ToArray();

// The server: SMTP and IMAP on free ports over one mail store, serving example.com.
var options = new SurlServerOptions
{
    ListenUrls = { "smtp://127.0.0.1:0", "imap://127.0.0.1:0" },
    AllowPlaintextAuthentication = scenario != "no-plaintext",
};
options.MailDomains.Add("example.com");
options.Mailboxes.Add("app@example.com:apppass");
options.Mailboxes.Add("ann@example.com:annpass");
await using SurlServer server = await SurlServer.StartAsync(options);
Uri smtpUrl = server.BoundUrls[0];
string imapUrl = $"{server.BoundUrls[1]}";

bool wasSent = SendReportMailAsTheApp();
if (!wasSent)
{
    return 1;
}

// The test: part 2 of Ann's first message, its header and then its body, over IMAP.
await using CurlClient client = CurlClient.Create();
string partHeader = await FetchAsync("INBOX;UID=1;SECTION=2.MIME");
string partBody = await FetchAsync("INBOX;UID=1;SECTION=2");
string? contentTypeLine = partHeader
    .Split("\r\n")
    .FirstOrDefault(line => line.StartsWith("Content-Type:", StringComparison.OrdinalIgnoreCase));
Console.WriteLine(contentTypeLine ?? "no part 2");
if (partBody.Length == 0)
{
    Console.WriteLine("FAIL: no attachment");
    return 1;
}

// The body is base64; FromBase64String skips the line ends. Then compare byte for byte.
byte[] attachedBytes = Convert.FromBase64String(partBody);
bool isTodaysReport = attachedBytes.AsSpan().SequenceEqual(todaysReport);
if (!isTodaysReport)
{
    Console.WriteLine($"FAIL: attachment is {attachedBytes.Length} bytes and differs from report.csv, {todaysReport.Length} bytes");
    return 1;
}

Console.WriteLine($"attachment matches report.csv, {attachedBytes.Length} bytes");
return 0;

// The app under test sends the report as an attachment, its mistakes chosen by the scenario.
bool SendReportMailAsTheApp()
{
    using var app = new SmtpClient(smtpUrl.Host, smtpUrl.Port)
    {
        Credentials = new NetworkCredential("app@example.com", "apppass"),
    };
    using var mail = new MailMessage("app@example.com", "ann@example.com", "Nightly build report", "The nightly build report is attached.");
    if (scenario != "no-attachment")
    {
        byte[] attachedReport = scenario == "old-report" ? lastWeeksReport : todaysReport;
        mail.Attachments.Add(new Attachment(new MemoryStream(attachedReport), "report.csv", "text/csv"));
    }

    try
    {
        app.Send(mail);
        return true;
    }
    catch (SmtpException refused)
    {
        Console.WriteLine($"app could not send: {refused.StatusCode}: {refused.Message}");
        return false;
    }
}

async Task<string> FetchAsync(string path)
{
    CurlRequest fetch = new(HttpMethod.Get, imapUrl + path)
    {
        Authentication = new CurlAuthenticationOptions { UserName = "ann@example.com", Password = "annpass" },
    };
    CurlResponse response = await client.SendAsync(fetch, CancellationToken.None);
    await using Stream bodyStream = response.Body;
    return await new StreamReader(bodyStream).ReadToEndAsync();
}
