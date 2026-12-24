// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Serves a file over FTP with Surl.Api, refusing the first login on purpose, and fetches it with
// Curl.Api, retrying a refused login after a wait. Run: dotnet run retry-login.cs -- [scenario]
//   retry      refuse one login; retry up to 3 times, 1 s apart (the default)
//   permanent  refuse one login; a client that counts a refused login as final, then a second fetch
//   wrong      refuse one login; the client sends a wrong password and retries twice
//   slow       refuse two logins; retry up to 3 times, 2 s apart
//   strict     no rule, but the server was not told to check a password sent in clear
// A second argument, such as "retries", prints only the lines that start with it.
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Codes;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Output;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "retry";

// A second argument, a label, prints only that label's lines, so each case checks one claim.
if (args.Length > 1)
{
    Console.SetOut(new LineFilter(Console.Out, args[1]));
}

int allowedRetries = scenario switch
{
    "permanent" => 0,
    "wrong" => 2,
    "strict" => 1,
    _ => 3,
};
TimeSpan waitBetweenAttempts = TimeSpan.FromSeconds(scenario == "slow" ? 2 : 1);

// The server: one account, one file, and a rule that refuses the first login (two for "slow")
// whatever the password. Its verbose log goes to a StringWriter; its events are recorded.
bool isStrict = scenario == "strict";
var serverLog = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "ftp://127.0.0.1:0" },
    Accounts = { new SurlAccount("app", "s3cret") },
    AllowPlaintextAuthentication = !isStrict,
    RecordExchanges = true,
    Log = TextWriter.Synchronized(serverLog),
    LogLevel = LogLevel.Verbose,
};
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
if (!isStrict)
{
    int refusedLogins = scenario == "slow" ? 2 : 1;
    options.Faults.Add(SurlFault.RefuseLogin() with { Times = refusedLogins });
}

await using SurlServer server = await SurlServer.StartAsync(options);
string password = scenario == "wrong" ? "wrong" : "s3cret";
var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}hello.txt")
{
    Authentication = new CurlAuthenticationOptions { UserName = "app", Password = password },
};

// The client: a refused login throws CurlException with LoginDenied (67); wait and try again,
// up to `allowedRetries` retries. Any other failure is not this program's to retry.
int retries = 0;
int attempt = 1;
bool hasFetchedFile = await TryFetchFileAsync(attempt);
while (!hasFetchedFile && retries < allowedRetries)
{
    Console.WriteLine($", waiting {waitBetweenAttempts.TotalSeconds} s");
    await Task.Delay(waitBetweenAttempts);
    retries++;
    attempt++;
    hasFetchedFile = await TryFetchFileAsync(attempt);
}

if (!hasFetchedFile)
{
    Console.WriteLine();
}

Console.WriteLine($"retries: {retries}");
if (scenario == "permanent")
{
    // The rule is spent, so the next fetch logs in.
    string nextContent = await FetchFileAsync();
    Console.Write($"next fetch: {nextContent}");
}

// What the server judged: each login, accepted or refused, and whether the rule refused it.
await server.StopAsync();
IEnumerable<string> logins = server.FindEvents(new SurlEventQuery { Kind = SurlEventKind.LoginJudged })
    .Cast<LoginJudgedEvent>()
    .Select(DescribeLogin);
Console.WriteLine($"logins: {string.Join(", ", logins)}");
foreach (SurlFaultRule rule in server.Faults.List())
{
    Console.WriteLine($"rule {rule.Id}: {rule.Remaining} left");
}

string logText = serverLog.ToString();
Console.WriteLine($"530 sent: {CountLinesContaining(logText, "530 Login incorrect")}");
Console.WriteLine($"PASS ****: {CountLinesContaining(logText, "PASS ****")}");
return hasFetchedFile ? 0 : 67;

// Prints the attempt's outcome, leaving the line open after a refusal for what the caller does next.
async Task<bool> TryFetchFileAsync(int attemptNumber)
{
    try
    {
        string content = await FetchFileAsync();
        Console.Write($"attempt {attemptNumber}: {content}");
        return true;
    }
    catch (CurlException failure) when (failure.Code == CurlCode.LoginDenied)
    {
        Console.Write($"attempt {attemptNumber}: {failure.Code} ({(int)failure.Code})");
        return false;
    }
}

// A new client for each fetch, so each is a fresh connection and a fresh login.
async Task<string> FetchFileAsync()
{
    await using CurlClient client = CurlClient.Create();
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    return await new StreamReader(body).ReadToEndAsync();
}

static string DescribeLogin(LoginJudgedEvent login) => login switch
{
    { IsAccepted: true } => "accepted",
    { IsRefusedByFault: true } => "refused by the rule",
    _ => "refused",
};

static int CountLinesContaining(string text, string fragment) =>
    text.Split('\n').Count(line => line.Contains(fragment));

// Shows only the lines that start with one label, and the indented lines under them.
sealed class LineFilter(TextWriter inner, string label) : TextWriter
{
    private readonly StringBuilder currentLine = new();
    private bool isKeeping;

    public override Encoding Encoding => inner.Encoding;

    public override void Write(char value)
    {
        if (value == '\r')
        {
            return;
        }

        if (value != '\n')
        {
            currentLine.Append(value);
            return;
        }

        string text = currentLine.ToString();
        currentLine.Clear();
        bool isLabelled = text.StartsWith(label);
        bool isIndentedUnderKeptLine = isKeeping && text.StartsWith(' ');
        isKeeping = isLabelled || isIndentedUnderKeptLine;
        if (!isKeeping)
        {
            return;
        }

        inner.Write(text + "\n");
        inner.Flush();
    }
}
