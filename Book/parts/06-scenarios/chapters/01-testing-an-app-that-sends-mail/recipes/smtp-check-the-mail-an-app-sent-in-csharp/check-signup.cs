// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of an app's sign-up mail: the app sends it with SmtpClient to an in-process Surl server,
// and the test reads it back over IMAP with Curl.Api and checks From, To and Subject.
// Run: dotnet run check-signup.cs [-- <case>]
//   (no argument)    the app sends the mail it should; the test passes
//   wrong-subject    the app misspells the subject
//   wrong-sender     the app sends from noreply@example.org
//   wrong-recipient  the app mails an@example.com instead of ann@example.com
//   no-plaintext     the server keeps its default, no password in clear without TLS
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Net;
using System.Net.Mail;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "right";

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

bool wasSent = SendSignUpMailAsTheApp();
if (!wasSent)
{
    return 1;
}

string? headerFields = await FetchAnnsFirstHeaderFieldsAsync();
if (headerFields is null)
{
    return 1;
}

Dictionary<string, string> receivedFields = ParseHeaderFields(headerFields);
var expectedFields = new Dictionary<string, string>
{
    ["From"] = "app@example.com",
    ["To"] = "ann@example.com",
    ["Subject"] = "Welcome to Example",
};

int wrongFieldCount = 0;
foreach ((string fieldName, string expectedValue) in expectedFields)
{
    string receivedValue = receivedFields.GetValueOrDefault(fieldName, "(none)");
    if (receivedValue == expectedValue)
    {
        Console.WriteLine($"{fieldName}: {receivedValue}");
        continue;
    }

    Console.WriteLine($"FAIL: {fieldName} is {receivedValue}, want {expectedValue}");
    wrongFieldCount++;
}

return wrongFieldCount == 0 ? 0 : 1;

// The app under test sends its sign-up mail, here with its mistakes chosen by the scenario.
bool SendSignUpMailAsTheApp()
{
    string sender = scenario == "wrong-sender" ? "noreply@example.org" : "app@example.com";
    string recipient = scenario == "wrong-recipient" ? "an@example.com" : "ann@example.com";
    string subject = scenario == "wrong-subject" ? "Welcome to Exmaple" : "Welcome to Example";

    using var app = new SmtpClient(smtpUrl.Host, smtpUrl.Port)
    {
        Credentials = new NetworkCredential("app@example.com", "apppass"),
    };
    using var mail = new MailMessage(sender, recipient, subject, "Thanks for signing up.");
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

// The test: Ann's first message, only its From, To and Subject fields, over IMAP.
async Task<string?> FetchAnnsFirstHeaderFieldsAsync()
{
    await using CurlClient client = CurlClient.Create();
    CurlRequest fetch = new(HttpMethod.Get, $"{imapUrl}INBOX;UID=1;SECTION=HEADER.FIELDS%20(FROM%20TO%20SUBJECT)")
    {
        Authentication = new CurlAuthenticationOptions { UserName = "ann@example.com", Password = "annpass" },
    };
    try
    {
        CurlResponse response = await client.SendAsync(fetch, CancellationToken.None);
        await using Stream body = response.Body;
        return await new StreamReader(body).ReadToEndAsync();
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"FAIL: no mail for ann@example.com (curl error {(int)failure.Code}: {failure.Message})");
        return null;
    }
}

// Each "Name: value" line becomes one entry.
Dictionary<string, string> ParseHeaderFields(string fields)
{
    return fields
        .Split("\r\n", StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.Split(": ", 2))
        .ToDictionary(pair => pair[0], pair => pair[1]);
}
