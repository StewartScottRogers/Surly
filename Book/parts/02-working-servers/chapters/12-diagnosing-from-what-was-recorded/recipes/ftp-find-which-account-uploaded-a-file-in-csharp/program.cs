// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Two accounts upload export.csv to an in-process Surl.Api FTP server: alice the right file, bob a wrong one, then
// alice one past the size limit. The test finds who stored the file from the server's record, by account and path.
// Run: dotnet run program.cs -- <case>
//   who             who stored /export.csv, and who stored it last
//   uploads         what each upload got back
//   file            what /export.csv holds now
//   refused         alice's exchanges with a STOR, against her store changes
//   log             the PASS lines in the server's verbose log
//   record          the PASS lines in the recorded exchanges
//   recording-off   the same uploads with RecordExchanges off: the record
//   plaintext-off   the same uploads with AllowPlaintextAuthentication off
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Authentication;
using Surl.Api;
using Surl.Output;
using Surl.Protocol.Abstractions;

string scenario = args[0];
const string ExportPath = "/export.csv";
string[] accountNames = ["alice", "bob"];

// The stand-in: two accounts, passwords taken over plain FTP, uploads up to 100 bytes, and the record kept.
var log = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "ftp://127.0.0.1:0" },
    Accounts = { new SurlAccount("alice", "north-7"), new SurlAccount("bob", "south-9") },
    AllowPlaintextAuthentication = scenario != "plaintext-off",
    AllowUploads = true,
    MaxFileSize = 100,
    RecordExchanges = scenario != "recording-off",
    Log = TextWriter.Synchronized(log),
    LogLevel = LogLevel.Verbose,
};
await using SurlServer server = await SurlServer.StartAsync(options);

// The uploads: one client, so one connection and one exchange, each.
IEnumerable<string> bigFileRows = Enumerable.Range(1, 20).Select(rowNumber => $"{rowNumber},42\n");
var uploadResults = new List<string>
{
    await UploadAsync("alice", "north-7", "id,total\n1,42\n"),
    await UploadAsync("bob", "south-9", "id,total\n1,0\n"),
    await UploadAsync("alice", "north-7", string.Concat(bigFileRows)),
};

try
{
    await WaitForEveryExchangeToEndAsync();
}
catch (InvalidOperationException)
{
    Console.WriteLine("RecordExchanges is off: the record throws InvalidOperationException");
    return 1;
}

switch (scenario)
{
    case "who":
        return PrintWhoStoredTheFile();
    case "uploads":
    case "plaintext-off":
        uploadResults.ForEach(Console.WriteLine);
        break;
    case "file":
        await PrintTheStoredFileAsync();
        break;
    case "refused":
        PrintAlicesUploadsAskedAgainstStored();
        break;
    case "log":
        // The log line for each exchange is written as it goes; stopping the server ends them all.
        await server.StopAsync();
        PrintPassLines(log.ToString());
        break;
    case "record":
        IEnumerable<string> textsSent = server.Exchanges.Select(exchange => Encoding.ASCII.GetString(exchange.Received));
        PrintPassLines(string.Concat(textsSent));
        break;
}

return 0;

// The finding: the store changes to the path in the exchanges that judged a login for each account, oldest first.
int PrintWhoStoredTheFile()
{
    List<AccountChange> changes = accountNames
        .SelectMany(StoreChangesBy)
        .OrderBy(accountChange => accountChange.Change.Sequence)
        .ToList();
    if (changes.Count == 0)
    {
        Console.WriteLine($"no store change to {ExportPath} in the record");
        return 1;
    }

    foreach (AccountChange accountChange in changes)
    {
        Console.WriteLine($"exchange {accountChange.Change.ExchangeId}: {accountChange.AccountName} stored {ExportPath}");
    }

    Console.WriteLine($"last stored by {changes[^1].AccountName}");
    return 0;
}

IEnumerable<AccountChange> StoreChangesBy(string accountName)
{
    var query = new SurlEventQuery { Account = accountName, Store = StoreKind.Content, Name = ExportPath };
    return server.FindEvents(query)
        .Select(change => new AccountChange(accountName, change));
}

async Task PrintTheStoredFileAsync()
{
    SurlFileContents storedFile = await server.Files.ReadAsync(ExportPath);
    Console.Write(Encoding.UTF8.GetString(storedFile.Bytes.Span));
}

void PrintAlicesUploadsAskedAgainstStored()
{
    int uploadsAsked = server.FindExchanges(new SurlEventQuery { Account = "alice" })
        .Select(exchange => Encoding.ASCII.GetString(exchange.Received))
        .Count(textSent => textSent.Contains("STOR export.csv\r\n"));
    var storeChangesQuery = new SurlEventQuery { Account = "alice", Store = StoreKind.Content, Name = ExportPath };
    int uploadsStored = server.FindEvents(storeChangesQuery).Count;
    Console.WriteLine($"alice: {uploadsAsked} exchanges with STOR export.csv, {uploadsStored} store change");
}

// The record is kept as exchanges run, so wait, with a bound, until every exchange that started has ended.
async Task WaitForEveryExchangeToEndAsync()
{
    for (int attempt = 0; attempt < 50; attempt++)
    {
        int startedCount = server.FindEvents(new SurlEventQuery { Kind = SurlEventKind.ExchangeStarted }).Count;
        int endedCount = server.FindEvents(new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded }).Count;
        if (startedCount == endedCount)
        {
            return;
        }

        await Task.Delay(200);
    }
}

async Task<string> UploadAsync(string account, string password, string content)
{
    await using CurlClient client = CurlClient.Create();
    var put = new CurlRequest(HttpMethod.Put, $"{server.BoundUrl}export.csv")
    {
        Body = CurlContent.FromBytes(Encoding.UTF8.GetBytes(content)),
        Authentication = new CurlAuthenticationOptions { UserName = account, Password = password },
    };
    try
    {
        await client.SendAsync(put, CancellationToken.None);
        return $"{account}: stored";
    }
    catch (CurlException failure)
    {
        return $"{account}: refused, curl code {(int)failure.Code} {failure.Code}";
    }
}

// The lines of a text that carry a PASS command, as they stand.
void PrintPassLines(string text)
{
    IEnumerable<string> passLines = text
        .Split('\n')
        .Where(line => line.Contains("PASS "));
    foreach (string line in passLines)
    {
        Console.WriteLine(line.Trim());
    }
}

// One store change, with the account whose login was judged on its exchange.
record AccountChange(string AccountName, SurlEvent Change);
