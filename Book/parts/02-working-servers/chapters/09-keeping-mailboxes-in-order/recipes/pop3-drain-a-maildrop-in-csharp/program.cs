// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A mail poller that drains a maildrop: Curl.Api lists an in-process Surl server's POP3 maildrop, retrieves every
// message into a file, deletes each, and the test checks that the store and a new session find it empty.
// Run: dotnet run program.cs [-- case]
//   (no argument)  drain three messages: retrieve each into a file, then DELE each
//   whole          the files hold the three orders, byte for byte what the store holds
//   next-session   a new session lists nothing
//   count          the store's message count before and after
//   empty          retrieve message 1 of the drained maildrop
//   listing        the listing before the drain: three lines, sizes the store gives
//   unwritable     the folder for the files does not exist: the save fails before any DELE
//   unwritable-kept  the same, and the store after it
//   rset           DELE each, then RSET, then the end of the session
//   rset-kept      the same, and a new session's listing
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

const string Owner = "ann@example.com";
string caseName = args.Length > 0 ? args[0] : "drain";

await using SurlServer server = await SurlServer.StartAsync(CreateRecordingPop3ServerOptions());
string pop3Url = $"{server.BoundUrls[0]}";
var login = new CurlAuthenticationOptions { UserName = Owner, Password = "annpass" };

// Three orders, put in as a delivery does; DeliverAsync returns once each is stored.
string[] subjects = ["Order 1 shipped", "Order 2 shipped", "Order 3 shipped"];
foreach (string subject in subjects)
{
    await server.Mail.DeliverAsync(Owner, Encoding.ASCII.GetBytes(ComposeOrder(subject)));
}

DirectoryInfo savedMessagesFolder = Directory.CreateTempSubdirectory("surl-drain-");
long lastEndedSequence = 0;

try
{
    return await RunCaseAsync();
}
finally
{
    savedMessagesFolder.Delete(true);
}

// POP3 on a free port for example.com, one mailbox. RecordExchanges makes the server record the end of each session,
// which is what the test waits for, because a deletion takes effect when the session ends with QUIT.
static SurlServerOptions CreateRecordingPop3ServerOptions()
{
    var options = new SurlServerOptions { ListenUrls = { "pop3://127.0.0.1:0" }, RecordExchanges = true };
    options.MailDomains.Add("example.com");
    options.Mailboxes.Add($"{Owner}:annpass");
    return options;
}

// One order as a message: the lines end in carriage return and line feed, as a message's do.
static string ComposeOrder(string subject) =>
    $"From: shop@example.com\r\nTo: {Owner}\r\nSubject: {subject}\r\n\r\nYour order is on its way.\r\n";

async Task<int> RunCaseAsync()
{
    switch (caseName)
    {
        case "listing":
            await CompareListingWithStoreAsync();
            return 0;
        case "unwritable" or "unwritable-kept":
            await DrainIntoMissingFolderAsync(shouldReportStore: caseName == "unwritable-kept");
            return 0;
        case "rset" or "rset-kept":
            await MarkEveryMessageThenResetAsync(shouldListNextSession: caseName == "rset-kept");
            return 0;
    }

    // The drain: every message is retrieved into a file first, and only then deleted.
    int retrievedCount;
    int deletedCount;
    await using (CurlClient client = CurlClient.Create())
    {
        (retrievedCount, deletedCount) = await DrainAsync(client, savedMessagesFolder.FullName);
    }

    // Disposing the client sent QUIT, which is what commits the deletions; wait for the server to record the end of
    // that session, with a bound, before reading anything it changed.
    await WaitForEndOfSessionAsync();

    switch (caseName)
    {
        case "whole":
            await CompareSavedFilesWithDeliveredOrdersAsync();
            return 0;
        case "next-session":
            await ReportNextSessionListingAsync();
            return 0;
        case "count":
            Console.WriteLine($"in the store after the drain: {await CountMessagesInStoreAsync()}");
            return 0;
        case "empty":
            return await RetrieveFromDrainedMaildropAsync();
        default:
            int savedFileCount = savedMessagesFolder.GetFiles("msg*.eml").Length;
            Console.WriteLine($"retrieved {retrievedCount}, deleted {deletedCount}, files {savedFileCount}");
            return 0;
    }
}

async Task CompareListingWithStoreAsync()
{
    await using CurlClient client = CurlClient.Create();
    string[] listingLines = await ListMaildropAsync(client);
    SurlMessagePage page = await server.Mail.ListMessagesAsync(Owner, "INBOX");
    IEnumerable<long> listedSizes = listingLines.Select(line => long.Parse(line.Split(' ')[1]));
    IEnumerable<long> storedSizes = page.Messages.Select(message => message.Size);
    bool isSameSizes = listedSizes.SequenceEqual(storedSizes);
    Console.WriteLine($"listing: {listingLines.Length} messages, octets match the store: {isSameSizes}");
}

async Task DrainIntoMissingFolderAsync(bool shouldReportStore)
{
    try
    {
        await using CurlClient client = CurlClient.Create();
        await DrainAsync(client, Path.Combine(savedMessagesFolder.FullName, "nosuch"));
    }
    catch (DirectoryNotFoundException)
    {
        Console.WriteLine("save failed: no DELE sent");
    }

    // The client is disposed, which ends its session; the server has recorded the end before the store is read.
    await WaitForEndOfSessionAsync();
    if (shouldReportStore)
    {
        Console.WriteLine($"in the store: {await CountMessagesInStoreAsync()}");
    }
}

async Task MarkEveryMessageThenResetAsync(bool shouldListNextSession)
{
    await using (CurlClient client = CurlClient.Create())
    {
        // DELE marks; RSET unmarks every message marked in the session.
        foreach (int messageNumber in Enumerable.Range(1, subjects.Length))
        {
            await SendPop3Async(client, "DELE", $"{messageNumber}");
        }

        await SendPop3Async(client, "RSET", "");
        Console.WriteLine("DELE 1, DELE 2, DELE 3, RSET sent");
    }

    await WaitForEndOfSessionAsync();
    if (shouldListNextSession)
    {
        await ReportNextSessionListingAsync();
    }
}

// The files were written before the deletion, from what RETR answered.
async Task CompareSavedFilesWithDeliveredOrdersAsync()
{
    foreach (int messageNumber in Enumerable.Range(1, subjects.Length))
    {
        string fileName = $"msg{messageNumber}.eml";
        byte[] savedBytes = await File.ReadAllBytesAsync(Path.Combine(savedMessagesFolder.FullName, fileName));
        string savedText = Encoding.ASCII.GetString(savedBytes);
        string subjectLine = savedText.Split("\r\n").First(line => line.StartsWith("Subject: "));
        bool isSameAsDelivered = savedText == ComposeOrder(subjects[messageNumber - 1]);
        Console.WriteLine($"{fileName}: {subjectLine}, same as delivered: {isSameAsDelivered}");
    }
}

async Task ReportNextSessionListingAsync()
{
    await using CurlClient nextClient = CurlClient.Create();
    string[] listingLines = await ListMaildropAsync(nextClient);
    Console.WriteLine($"next session lists {listingLines.Length} messages");
}

async Task<int> RetrieveFromDrainedMaildropAsync()
{
    try
    {
        await using CurlClient client = CurlClient.Create();
        await SendPop3Async(client, "RETR", "1");
        return 0;
    }
    catch (CurlException failed)
    {
        Console.WriteLine($"curl error {(int)failed.Code}: {failed.Message}");
        return (int)failed.Code;
    }
}

// A POP3 command is the request's method; curl appends the URL's path to it. The answer is the response body.
async Task<byte[]> SendPop3Async(CurlClient client, string command, string path)
{
    var request = new CurlRequest(new HttpMethod(command), pop3Url + path) { Authentication = login };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    using var answer = new MemoryStream();
    await body.CopyToAsync(answer);
    return answer.ToArray();
}

// LIST: one line a message, its number and its size in octets.
async Task<string[]> ListMaildropAsync(CurlClient client)
{
    var request = new CurlRequest(HttpMethod.Get, pop3Url) { Authentication = login };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string listing = await new StreamReader(body, Encoding.ASCII).ReadToEndAsync();
    return listing.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
}

// The drain: list, retrieve each message into a file, and only when every file is written delete each message. A
// failure while saving throws before the first DELE, so nothing is deleted that was not saved.
async Task<(int RetrievedCount, int DeletedCount)> DrainAsync(CurlClient client, string folder)
{
    string[] listingLines = await ListMaildropAsync(client);
    int[] messageNumbers = listingLines
        .Select(line => int.Parse(line.Split(' ')[0]))
        .ToArray();
    foreach (int messageNumber in messageNumbers)
    {
        byte[] message = await SendPop3Async(client, "RETR", $"{messageNumber}");
        await File.WriteAllBytesAsync(Path.Combine(folder, $"msg{messageNumber}.eml"), message);
    }

    foreach (int messageNumber in messageNumbers)
    {
        await SendPop3Async(client, "DELE", $"{messageNumber}");
    }

    return (messageNumbers.Length, messageNumbers.Length);
}

// The end of the client's session, as the server records it: the exchange has ended, so QUIT has been handled.
async Task WaitForEndOfSessionAsync()
{
    var nextEndedQuery = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded, AfterSequence = lastEndedSequence };
    SurlEvent ended = await server.WaitForEventAsync(nextEndedQuery, TimeSpan.FromSeconds(10));
    lastEndedSequence = ended.Sequence;
}

// What the store holds for Ann, read with no client.
async Task<int> CountMessagesInStoreAsync()
{
    SurlMessagePage page = await server.Mail.ListMessagesAsync(Owner, "INBOX");
    return page.Messages.Count;
}
