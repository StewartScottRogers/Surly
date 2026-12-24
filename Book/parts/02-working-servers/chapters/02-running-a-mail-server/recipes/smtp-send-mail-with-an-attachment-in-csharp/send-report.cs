// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of an app that mails a report as an attachment: the app builds the message with Curl.Api's
// CurlMultipartContent and sends it to an in-process Surl server; the test waits for the delivery,
// reads the stored bytes with Mail.ReadMessageAsync, and checks the attachment is the report.
// Run: dotnet run send-report.cs [-- <case>]
//   (no argument)  send, then decode the attachment and compare it with the report
//   top            the same send, then the message's own header
//   parts          the same send, then each part's header
//   text           the same send, then part 1's text
//   as-is          the report attached with no content type or encoder, then part 2's header
//   missing        the report attached from a file that is not there
//   as-is-body     as as-is, then whether part 2's body is the report unchanged
//   header-names   the same send, then the names of every field in the message's header, in order
//   no-login       the send with no login, then what the server answered
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using System.Text.RegularExpressions;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string caseName = args.Length > 0 ? args[0] : "check";
byte[] report = Encoding.ASCII.GetBytes("date,builds,failures\n2026-11-17,44,2\n2026-11-18,41,0\n2026-11-19,42,3\n");

// SMTP on a free port for example.com, recording exchanges so the test can wait on events.
var options = new SurlServerOptions { ListenUrls = { "smtp://127.0.0.1:0" }, RecordExchanges = true };
options.MailDomains.Add("example.com");
options.Mailboxes.Add("app@example.com:apppass");
options.Mailboxes.Add("ann@example.com:annpass");
await using SurlServer server = await SurlServer.StartAsync(options);

// The app: a text part and the report, base64 encoded, as one multipart message.
CurlMimePart attachment = ChooseAttachment(caseName, report);
await using CurlClient client = CurlClient.Create();
bool shouldLogIn = caseName != "no-login";
bool wasSent = await SendReportAsync(client, server, attachment, shouldLogIn);
if (!wasSent)
{
    return 0;
}

// Delivery is asynchronous: wait for Ann's, with a bound, then read the bytes the server stored.
var annsDelivery = new SurlEventQuery { Kind = SurlEventKind.StoreChanged, Store = StoreKind.Mail, Name = "ann@example.com" };
SurlEvent deliveryEvent = await server.WaitForEventAsync(annsDelivery, TimeSpan.FromSeconds(10), CancellationToken.None);
var delivered = (StoreChangedEvent)deliveryEvent;
Console.WriteLine($"delivered: {delivered.Name}");
SurlMailMessage message = await server.Mail.ReadMessageAsync("ann@example.com", "INBOX", 1);
string messageText = Encoding.ASCII.GetString(message.Bytes.Span);

string topHeader = ReadTopHeader(messageText);
List<MimePart> parts = SplitIntoParts(messageText, topHeader);

switch (caseName)
{
    case "top":
        PrintTopHeaderLines(topHeader);
        break;
    case "parts" or "as-is":
        PrintPartHeaders(parts);
        break;
    case "as-is-body":
        PrintWhetherPartTwoIsTheReport(parts, report);
        break;
    case "header-names":
        Console.WriteLine(string.Join(", ", ReadFieldNames(topHeader)));
        break;
    case "text":
        Console.WriteLine(parts[0].Body);
        break;
    default:
        CheckAttachmentIsTheReport(parts, report);
        break;
}

return 0;

static CurlMimePart ChooseAttachment(string caseName, byte[] report) => caseName switch
{
    "as-is" or "as-is-body" => CurlMimePart.Bytes(null, report) with { FileName = "report.csv" },
    "missing" => CurlMimePart.File(null, "nosuch.csv") with { ContentType = "text/csv", Encoder = "base64" },
    _ => CurlMimePart.Bytes(null, report) with { FileName = "report.csv", ContentType = "text/csv", Encoder = "base64" },
};

// Sends the message and says whether the server took it; a refused or failed send prints why.
static async Task<bool> SendReportAsync(CurlClient client, SurlServer server, CurlMimePart attachment, bool shouldLogIn)
{
    CurlMimePart text = CurlMimePart.Text(null, "The nightly build report is attached.");
    var mail = new CurlRequest(HttpMethod.Post, $"{server.BoundUrl}example.com")
    {
        Authentication = shouldLogIn ? new CurlAuthenticationOptions { UserName = "app@example.com", Password = "apppass" } : null,
        Mail = new CurlMailOptions { MailFrom = "app@example.com", MailRecipients = ["ann@example.com"] },
        Headers = [new("Subject", "Nightly build report"), new("From", "app@example.com"), new("To", "ann@example.com")],
        Body = new CurlMultipartContent([text, attachment]),
    };

    try
    {
        CurlResponse sent = await client.SendAsync(mail, CancellationToken.None);
        await sent.Body.DisposeAsync();
        Console.WriteLine($"SMTP {sent.StatusCode}");
        return true;
    }
    catch (CurlException failed)
    {
        if (!shouldLogIn)
        {
            Console.WriteLine(failed.Message);
        }

        Console.WriteLine($"not sent: curl error {(int)failed.Code} {failed.Code}");
        return false;
    }
}

// The MIME parts: the message's header names the boundary; each part is a header, a blank line and a body.
static string ReadTopHeader(string messageText) => messageText[..messageText.IndexOf("\r\n\r\n")];

static List<MimePart> SplitIntoParts(string messageText, string topHeader)
{
    string boundary = Regex.Match(topHeader, "boundary=\"?([^\"\r\n;]+)").Groups[1].Value;
    string body = messageText[(topHeader.Length + 4)..];
    return body
        .Split("--" + boundary)
        .Skip(1)
        .TakeWhile(section => !section.StartsWith("--"))
        .Select(section => section[2..^2])
        .Select(ParsePart)
        .ToList();
}

// A part with no header of its own starts with the blank line.
static MimePart ParsePart(string section)
{
    if (section.StartsWith("\r\n"))
    {
        return new MimePart(Header: "", Body: section[2..]);
    }

    int headerEnd = section.IndexOf("\r\n\r\n");
    return new MimePart(Header: section[..headerEnd], Body: section[(headerEnd + 4)..]);
}

static void PrintTopHeaderLines(string topHeader)
{
    IEnumerable<string> wantedLines = topHeader
        .Split("\r\n")
        .Where(line => Regex.IsMatch(line, "^(Content-Type|Mime-Version|Subject|From|To):"));
    foreach (string line in wantedLines)
    {
        Console.WriteLine(line);
    }
}

static void PrintPartHeaders(List<MimePart> parts)
{
    for (int index = 0; index < parts.Count; index++)
    {
        Console.WriteLine($"part {index + 1}: {DescribeHeader(parts[index])}");
    }
}

static string DescribeHeader(MimePart part)
{
    if (part.Header == "")
    {
        return "no header";
    }

    return part.Header.Replace("\r\n", " | ");
}

static void PrintWhetherPartTwoIsTheReport(List<MimePart> parts, byte[] report)
{
    string partTwoBody = parts[1].Body;
    bool isReportUnchanged = partTwoBody == Encoding.ASCII.GetString(report);
    if (!isReportUnchanged)
    {
        Console.WriteLine("part 2 differs from the report");
        return;
    }

    Console.WriteLine($"part 2: the report's {partTwoBody.Length} bytes, unencoded");
}

// A line that starts with white space continues the field above it, so it has no name of its own.
static IEnumerable<string> ReadFieldNames(string topHeader) => topHeader
    .Split("\r\n")
    .Where(line => !char.IsWhiteSpace(line[0]))
    .Select(line => line[..line.IndexOf(':')]);

// The test: the part marked as an attachment, decoded from base64, is the report byte for byte.
static void CheckAttachmentIsTheReport(List<MimePart> parts, byte[] report)
{
    MimePart attached = parts.Single(part => part.Header.Contains("Content-Disposition: attachment"));
    byte[] decoded = Convert.FromBase64String(attached.Body);
    string fileName = Regex.Match(attached.Header, "filename=\"([^\"]+)\"").Groups[1].Value;
    bool isTheReport = decoded.AsSpan().SequenceEqual(report);
    if (!isTheReport)
    {
        Console.WriteLine($"{fileName} differs from the report");
        return;
    }

    Console.WriteLine($"{fileName}: {decoded.Length} bytes, the same as the report");
}

record MimePart(string Header, string Body);
