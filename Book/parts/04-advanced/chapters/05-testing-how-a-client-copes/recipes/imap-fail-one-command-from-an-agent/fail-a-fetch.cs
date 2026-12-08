// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tests how a mail app copes with one IMAP command answered NO: surl-mcp runs a server with a
// fault rule, curl-mcp's curl tool fetches as the app would, and surl-mcp's events and exchanges show
// the server's side.
// Run: dotnet run fail-a-fetch.cs -- <case>
//   first-fails  the first fetch is answered NO; the same fetch again works (the default)
//   search       a SEARCH works while the rule for the fetch still waits
//   retry-alone  curl's --retry alone does not retry the NO
//   retry-all    --retry-all-errors does
//   select       the rule is for SELECT, so the failure comes before any fetch
//   reply        the server's side of the refused fetch, from get_exchanges
//   log          the start warning and the fault_applied event
//   count        list_faults after two fetches
//   absent       a refused fetch and a message that does not exist, as curl and as the server see them
//   late-rule    no rule at start; add_fault during the test, then remove_fault
//   bad-shape    a rule whose reply is not in IMAP's shape
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string FirstMessageText = "INBOX;UID=1;SECTION=TEXT";
string scenario = args.Length > 0 ? args[0] : "first-fails";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "imap://127.0.0.1:0" },
    ["arguments"] = ServerArguments(),
});
if (started.IsError == true)
{
    JsonElement refused = started.StructuredContent!.Value;
    Console.WriteLine($"start_server refused: {refused.GetProperty("exit_code")} {refused.GetProperty("exit_code_name")}: {refused.GetProperty("lines")[0]}");
    return 2;
}

JsonElement server = started.StructuredContent!.Value;
string serverId = server.GetProperty("server_id").GetString()!;
string imapUrl = server.GetProperty("bound_urls")[0].GetString()!;

await DeliverTheShippingNoticesAsync();

switch (scenario)
{
    case "search":
        Console.WriteLine($"search: {Describe(await FetchAsAccountAsync("ann", "INBOX?ALL"))}");
        Console.WriteLine($"fetch: {Describe(await FetchAsAccountAsync("ann", FirstMessageText))}");
        break;
    case "retry-alone":
        // curl's own retries: --retry alone does not count a NO as transient.
        JsonElement retriedAlone = await FetchAsAccountAsync("ann", FirstMessageText,
            "--retry", "2", "--retry-delay", "1", "-w", "retries %{num_retries}\n");
        Console.WriteLine($"ann, --retry: {Describe(retriedAlone)}");
        break;
    case "retry-all":
        JsonElement retriedOnAllErrors = await FetchAsAccountAsync("ann", FirstMessageText,
            "--retry", "2", "--retry-all-errors", "--retry-delay", "1", "-w", "retries %{num_retries}\n");
        Console.WriteLine($"ann, --retry-all-errors: {Describe(retriedOnAllErrors)}");
        break;
    case "select":
        Console.WriteLine($"search: {Describe(await FetchAsAccountAsync("ann", "INBOX?ALL"))}");
        Console.WriteLine($"search again: {Describe(await FetchAsAccountAsync("ann", "INBOX?ALL"))}");
        break;
    case "reply":
    case "absent":
        await PrintTheServersRepliesAsync();
        break;
    case "log":
        await PrintTheStartWarningAndTheEventAsync();
        break;
    case "count":
        await PrintWhatIsLeftOfEachRuleAfterTwoFetchesAsync();
        break;
    case "late-rule":
        await AddAndRemoveARuleDuringTheTestAsync();
        break;
    case "bad-shape":
        break;
    default:
        Console.WriteLine($"fetch 1: {Describe(await FetchAsAccountAsync("ann", FirstMessageText))}");
        Console.WriteLine($"fetch 2: {Describe(await FetchAsAccountAsync("ann", FirstMessageText))}");
        break;
}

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

// The server: IMAP for example.com with two accounts, and the rules the case needs. The rules are
// per account, so the retry case can try two ways of retrying on one server.
List<string> ServerArguments()
{
    const string RefuseOneFetch = "reply=NO [SERVERBUG] fetch failed;times=1";
    var serverArguments = new List<string>
    {
        "--mail-domain", "example.com",
        "--mailbox", "ann@example.com:annpass",
        "--mailbox", "bob@example.com:bobpass",
    };

    switch (scenario)
    {
        case "late-rule":
            break;
        case "bad-shape":
            serverArguments.AddRange(["--fault", "error;scheme=imap;command=FETCH;reply=250 OK"]);
            break;
        case "select":
            serverArguments.AddRange(["--fault", "error;scheme=imap;command=SELECT;account=ann@example.com;reply=NO [UNAVAILABLE] store busy;times=1"]);
            break;
        default:
            serverArguments.AddRange(["--fault", $"error;scheme=imap;command=FETCH;account=ann@example.com;{RefuseOneFetch}"]);
            serverArguments.AddRange(["--fault", $"error;scheme=imap;command=FETCH;account=bob@example.com;{RefuseOneFetch}"]);
            break;
    }

    return serverArguments;
}

// The mail the app will fetch, put in each account's store with no client.
async Task DeliverTheShippingNoticesAsync()
{
    string[] recipients = ["ann@example.com", "bob@example.com"];
    foreach (string recipient in recipients)
    {
        await surl.CallToolAsync("seed_mail", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["to"] = recipient,
            ["message"] = $"From: shop@example.com\r\nTo: {recipient}\r\nSubject: Order 1042 has shipped\r\n\r\nYour order is on its way.\r\n",
        });
    }
}

async Task PrintTheServersRepliesAsync()
{
    await FetchAsAccountAsync("ann", FirstMessageText);
    if (scenario == "absent")
    {
        // Ann's rule is spent, and her store has no message with UID 99.
        Console.WriteLine($"uid 99: {Describe(await FetchAsAccountAsync("ann", "INBOX;UID=99;SECTION=TEXT"))}");
    }

    await WaitUntilEveryExchangeHasEndedAsync();

    CallToolResult exchanges = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    IEnumerable<string?> sentData = exchanges.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .SelectMany(exchange => exchange.GetProperty("chunks").EnumerateArray())
        .Where(chunk => chunk.GetProperty("direction").GetString() == "sent")
        .Select(chunk => chunk.GetProperty("data").GetString());
    string sentText = string.Concat(sentData);

    IEnumerable<string> fetchReplies = sentText
        .Split("\r\n")
        .Where(line => Regex.IsMatch(line, "^A00[34] "));
    foreach (string line in fetchReplies)
    {
        Console.WriteLine(line);
    }
}

// The server records an exchange a moment after curl has its answer: ask until every exchange
// that started has ended, for at most 10 s, before reading the record.
async Task WaitUntilEveryExchangeHasEndedAsync()
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (DateTime.UtcNow < deadline)
    {
        bool hasEveryExchangeEnded = await HasEveryExchangeEndedAsync();
        if (hasEveryExchangeEnded)
        {
            return;
        }

        await Task.Delay(100);
    }
}

async Task<bool> HasEveryExchangeEndedAsync()
{
    CallToolResult seen = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_started", "exchange_ended" },
    });
    List<string?> eventKinds = seen.StructuredContent!.Value
        .GetProperty("events")
        .EnumerateArray()
        .Select(serverEvent => serverEvent.GetProperty("kind").GetString())
        .ToList();
    int startedCount = eventKinds.Count(kind => kind == "exchange_started");
    int endedCount = eventKinds.Count(kind => kind == "exchange_ended");
    return startedCount == endedCount;
}

async Task PrintTheStartWarningAndTheEventAsync()
{
    await FetchAsAccountAsync("ann", FirstMessageText);
    IEnumerable<string> warningLines = server
        .GetProperty("log_lines")
        .EnumerateArray()
        .Select(line => line.GetString()!)
        .Where(line => line.Contains("misbehave"));
    foreach (string line in warningLines)
    {
        Console.WriteLine(line);
    }

    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "fault_applied" },
    });
    foreach (JsonElement appliedFault in events.StructuredContent!.Value.GetProperty("events").EnumerateArray())
    {
        string kind = appliedFault.GetProperty("kind").GetString()!;
        string ruleId = appliedFault.GetProperty("rule_id").GetString()!;
        string faultKind = appliedFault.GetProperty("fault_kind").GetString()!;
        string stage = appliedFault.GetProperty("stage").GetString()!;
        Console.WriteLine($"{kind}: rule {ruleId}, {faultKind}, stage {stage}");
    }
}

async Task PrintWhatIsLeftOfEachRuleAfterTwoFetchesAsync()
{
    await FetchAsAccountAsync("ann", FirstMessageText);
    await FetchAsAccountAsync("ann", FirstMessageText);
    JsonElement rules = await ListFaultsAsync();
    foreach (JsonElement rule in rules.EnumerateArray())
    {
        Console.WriteLine($"{rule.GetProperty("fault_id").GetString()} remaining: {rule.GetProperty("remaining")}");
    }
}

async Task AddAndRemoveARuleDuringTheTestAsync()
{
    Console.WriteLine($"before: {Describe(await FetchAsAccountAsync("ann", FirstMessageText))}");

    CallToolResult added = await surl.CallToolAsync("add_fault", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["fault"] = "error;scheme=imap;command=FETCH;reply=NO [SERVERBUG] fetch failed",
    });
    string ruleId = added.StructuredContent!.Value.GetProperty("fault_id").GetString()!;
    Console.WriteLine($"with the rule: {Describe(await FetchAsAccountAsync("ann", FirstMessageText))}");
    Console.WriteLine($"with the rule again: {Describe(await FetchAsAccountAsync("ann", FirstMessageText))}");

    await surl.CallToolAsync("remove_fault", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["fault_id"] = ruleId,
    });
    JsonElement rulesLeft = await ListFaultsAsync();
    Console.WriteLine($"removed {ruleId}, rules left: {rulesLeft.GetArrayLength()}");
    Console.WriteLine($"after: {Describe(await FetchAsAccountAsync("ann", FirstMessageText))}");
}

// One read as the account, with curl's own arguments; -s -S keeps the progress meter out and the errors in.
async Task<JsonElement> FetchAsAccountAsync(string accountName, string path, params string[] extraArguments)
{
    string[] curlArguments =
    [
        "-s", "-S", .. extraArguments,
        "-u", $"{accountName}@example.com:{accountName}pass",
        imapUrl + path,
    ];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}

// What the agent sees of one answer: curl's exit code and its error line, or the text it fetched.
static string Describe(JsonElement answer)
{
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    string writtenOut = answer.GetProperty("standardOutput").GetProperty("content").GetString()!.Trim();
    string errorText = answer.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
    string outputOnOneLine = writtenOut.Replace("\r\n", " | ").Replace("\n", " | ");
    if (exitCode == 0)
    {
        return $"exit 0, {outputOnOneLine}";
    }

    if (outputOnOneLine == "")
    {
        return $"exit {exitCode}, {errorText}";
    }

    return $"exit {exitCode}, {errorText} | {outputOnOneLine}";
}

async Task<JsonElement> ListFaultsAsync()
{
    CallToolResult listed = await surl.CallToolAsync("list_faults", new Dictionary<string, object?> { ["server_id"] = serverId });
    return listed.StructuredContent!.Value.GetProperty("faults");
}
