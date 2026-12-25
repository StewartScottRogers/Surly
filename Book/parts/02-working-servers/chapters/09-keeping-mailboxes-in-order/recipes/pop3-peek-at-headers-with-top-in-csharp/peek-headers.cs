// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A mail poller that reads headers first: Curl.Api sends POP3 UIDL and TOP to an in-process Surl
// server, parses each Subject, and retrieves in full only the message it wants.
// Run: dotnet run peek-headers.cs [-- <case>]
//   (no argument)  UIDL, TOP n 0 for each message, then the one about a delay in full
//   lines          TOP 2 2: the header and the first two body lines
//   whole          TOP 2 99 against RETR 2
//   after-delete   DELE 1, then UIDL in the same session and in a new one
//   missing        TOP for a message that is not there
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

const string Owner = "ann@example.com";
string caseName = args.Length > 0 ? args[0] : "scan";

await using SurlServer server = await SurlServer.StartAsync(CreatePop3ServerOptions());
string pop3Url = $"{server.BoundUrls[0]}";

string[] subjects = ["Order 1 shipped", "Order 2 delayed", "Order 3 shipped"];
foreach (string subject in subjects)
{
    string order = $"From: shop@example.com\r\nTo: {Owner}\r\nSubject: {subject}\r\n\r\nFirst line.\r\nSecond line.\r\nThird line.\r\n";
    await server.Mail.DeliverAsync(Owner, Encoding.ASCII.GetBytes(order));
}

await using CurlClient client = CurlClient.Create();
var login = new CurlAuthenticationOptions { UserName = Owner, Password = "annpass" };

switch (caseName)
{
    case "lines":
        await ShowFirstTwoBodyLinesAsync();
        return 0;
    case "whole":
        await CompareTopWithRetrieveAsync();
        return 0;
    case "after-delete":
        await ListBeforeAndAfterDeletionTakesEffectAsync();
        return 0;
    case "missing":
        return await PeekAtMissingMessageAsync();
}

int delayedMessageNumber = await FindDelayedOrderByHeadersAsync();

// Only the delayed order is retrieved in full: a path with a number alone is RETR.
string fullMessage = await SendPop3Async(client, "RETR", $"{delayedMessageNumber}");
SurlMessagePage page = await server.Mail.ListMessagesAsync(Owner, "INBOX");
long storedSize = page.Messages.Single(message => message.Uid == delayedMessageNumber).Size;
Console.WriteLine($"retrieved message {delayedMessageNumber}: {fullMessage.Length} bytes, the store says {storedSize}");
return 0;

// POP3 on a free port, example.com, one mailbox.
static SurlServerOptions CreatePop3ServerOptions()
{
    var options = new SurlServerOptions { ListenUrls = { "pop3://127.0.0.1:0" } };
    options.MailDomains.Add("example.com");
    options.Mailboxes.Add($"{Owner}:annpass");
    return options;
}

// A POP3 command is the request's method; curl appends the URL path to it, so "TOP" with the path
// "2%200" sends "TOP 2 0". The answer is the response body.
async Task<string> SendPop3Async(CurlClient sessionClient, string command, string path)
{
    var request = new CurlRequest(new HttpMethod(command), pop3Url + path) { Authentication = login };
    CurlResponse response = await sessionClient.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    return await new StreamReader(body, Encoding.ASCII).ReadToEndAsync();
}

// UIDL gives each message's number and unique ID; TOP n 0 gives its header alone.
async Task<int> FindDelayedOrderByHeadersAsync()
{
    string uniqueIdListing = await SendPop3Async(client, "UIDL", "");
    string[] uniqueIdLines = uniqueIdListing.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
    int wantedNumber = 0;
    foreach (string uniqueIdLine in uniqueIdLines)
    {
        string messageNumber = uniqueIdLine.Split(' ')[0];
        string header = await SendPop3Async(client, "TOP", $"{messageNumber}%200");
        string subject = ReadSubject(header);
        Console.WriteLine($"{uniqueIdLine}: {subject} ({header.Length} header bytes)");
        if (subject.Contains("delayed"))
        {
            wantedNumber = int.Parse(messageNumber);
        }
    }

    return wantedNumber;
}

static string ReadSubject(string header)
{
    const string SubjectPrefix = "Subject: ";
    string subjectLine = header.Split("\r\n").Single(line => line.StartsWith(SubjectPrefix));
    return subjectLine.Substring(SubjectPrefix.Length);
}

async Task ShowFirstTwoBodyLinesAsync()
{
    string topAnswer = await SendPop3Async(client, "TOP", "2%202");
    string bodyLines = topAnswer.Split("\r\n\r\n")[1];
    Console.Write(bodyLines);
}

// More lines than the body has: TOP answers the whole message, byte for byte what RETR answers.
async Task CompareTopWithRetrieveAsync()
{
    string topAnswer = await SendPop3Async(client, "TOP", "2%2099");
    string retrieveAnswer = await SendPop3Async(client, "RETR", "2");
    bool isSameMessage = topAnswer == retrieveAnswer;
    Console.WriteLine($"TOP 2 99: {topAnswer.Length} bytes; RETR 2: {retrieveAnswer.Length} bytes; same: {isSameMessage}");
}

async Task ListBeforeAndAfterDeletionTakesEffectAsync()
{
    // DELE in this client's session; the session lists 2 and 3 under their old numbers until it ends.
    await SendPop3Async(client, "DELE", "1");
    string sameSessionListing = await SendPop3Async(client, "UIDL", "");
    Console.Write($"same session:\n{sameSessionListing.Replace("\r\n", "\n")}");

    // A new client is a new session; disposing the first sends QUIT, which makes the deletion take effect.
    await client.DisposeAsync();
    await WaitUntilStoreNoLongerHoldsAsync(uid: 1);

    await using CurlClient nextClient = CurlClient.Create();
    string nextSessionListing = await SendPop3Async(nextClient, "UIDL", "");
    Console.Write($"next session:\n{nextSessionListing.Replace("\r\n", "\n")}");
}

// The server applies the deletion when it handles that QUIT, a moment after the client is gone: wait,
// for up to 10 s, until the store no longer holds the message.
async Task WaitUntilStoreNoLongerHoldsAsync(long uid)
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (await IsInStoreAsync(uid) && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
    }
}

async Task<bool> IsInStoreAsync(long uid)
{
    SurlMessagePage inbox = await server.Mail.ListMessagesAsync(Owner, "INBOX");
    return inbox.Messages.Any(message => message.Uid == uid);
}

async Task<int> PeekAtMissingMessageAsync()
{
    try
    {
        await SendPop3Async(client, "TOP", "9%200");
        return 0;
    }
    catch (CurlException failed)
    {
        Console.WriteLine($"curl error {(int)failed.Code}: {failed.Message}");
        return 1;
    }
}
