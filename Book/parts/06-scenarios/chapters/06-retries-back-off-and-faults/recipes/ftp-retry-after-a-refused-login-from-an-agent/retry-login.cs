// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent makes a surl-mcp FTP server refuse the first login on purpose, fetches a file through
// curl-mcp with retries, and reads what the server judged. Run: dotnet run retry-login.cs -- <case>
//   curl        the curl tool with --retry 3 --retry-all-errors (the default)
//   retry-only  the curl tool with --retry 3 alone, then a second call
//   wrong       the curl tool with a wrong password and --retry 2 --retry-all-errors --retry-delay 1
//   slow        a rule that refuses two logins; the curl tool with --retry-delay 2
//   transfer    transfer in a loop, with the agent's own one-second wait
//   strict      no rule, and a server not told to check a password sent in clear
// A second argument, such as "retries", prints only the lines that start with it.
#:package ModelContextProtocol.Core@2.4.0

using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "curl";

// A second argument, a label, prints only that label's lines, so each case checks one claim.
if (args.Length > 1)
{
    Console.SetOut(new LineFilter(Console.Out, args[1]));
}

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// An FTP server on a free port with one account and one file in memory, then a rule that
// refuses the first login (two for "slow") whatever the password.
bool isStrict = scenario == "strict";
string[] serverArguments = isStrict
    ? ["--user", "app:s3cret"]
    : ["--user", "app:s3cret", "--allow-plaintext-auth"];
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "ftp://127.0.0.1:0" },
    ["arguments"] = serverArguments,
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string fileUrl = startedServer.GetProperty("bound_urls")[0].GetString()! + "hello.txt";
if (!isStrict)
{
    await AddRefuseLoginRuleAsync();
}

if (scenario == "transfer")
{
    await FetchWithTransferUntilLoggedInAsync();
}
else
{
    await FetchWithCurlToolAsync();
}

await PrintJudgedLoginsAsync();
await PrintFaultRulesAsync();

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

async Task AddRefuseLoginRuleAsync()
{
    string fault = scenario == "slow" ? "refuse-login;times=2" : "refuse-login;times=1";
    CallToolResult added = await surl.CallToolAsync("add_fault", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["fault"] = fault,
    });
    Console.WriteLine($"add_fault: {added.StructuredContent!.Value.GetProperty("fault_id")}");
}

// transfer makes one attempt each call and takes the account in the URL; a refused login is
// a tool error with exit code 67, so the agent waits a second and calls again.
async Task FetchWithTransferUntilLoggedInAsync()
{
    string urlWithLogin = fileUrl.Replace("ftp://", "ftp://app:s3cret@");
    for (int attempt = 1; attempt <= 4; attempt++)
    {
        CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = urlWithLogin });
        JsonElement answer = ParseToolAnswer(fetched);
        bool isToolError = fetched.IsError == true;
        Console.Write($"transfer {attempt}: tool error: {YesOrNo(isToolError)}");
        if (!isToolError)
        {
            Console.Write($", {answer.GetProperty("body").GetProperty("content").GetString()}");
            return;
        }

        JsonElement exitCode = answer.GetProperty("failure").GetProperty("exitCode");
        Console.WriteLine($", exit code {exitCode}, waiting 1 s");
        await Task.Delay(TimeSpan.FromSeconds(1));
    }
}

async Task FetchWithCurlToolAsync()
{
    string[] curlOptions = scenario switch
    {
        "retry-only" => ["-u", "app:s3cret", "--retry", "3"],
        "wrong" => ["-u", "app:wrong", "--retry", "2", "--retry-all-errors", "--retry-delay", "1"],
        "slow" => ["-u", "app:s3cret", "--retry", "3", "--retry-all-errors", "--retry-delay", "2"],
        "strict" => ["-u", "app:s3cret", "--retry", "1", "--retry-all-errors", "--retry-delay", "1"],
        _ => ["-u", "app:s3cret", "--retry", "3", "--retry-all-errors"],
    };
    await RunCurlAsync(curlOptions);
    if (scenario == "retry-only")
    {
        await RunCurlAsync(["-u", "app:s3cret"]);
    }
}

// The curl tool runs a curl command line in-process; print its exit code and both streams.
async Task RunCurlAsync(string[] curlOptions)
{
    string[] curlArguments = new[] { "--no-progress-meter", "-w", "%{exitcode} %{num_retries}\n" }
        .Concat(curlOptions)
        .Append(fileUrl)
        .ToArray();
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    JsonElement answer = ParseToolAnswer(ran);
    bool isToolError = ran.IsError == true;
    Console.WriteLine($"curl: exit {answer.GetProperty("exitCode")}, tool error: {YesOrNo(isToolError)}");
    IEnumerable<string> outputLines = Lines(answer, "standardOutput")
        .Concat(Lines(answer, "standardError"));
    foreach (string line in outputLines)
    {
        Console.WriteLine($"  {line}");
    }
}

// What the server judged: each login, accepted or refused, and whether the rule refused it.
async Task PrintJudgedLoginsAsync()
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
    });
    IEnumerable<string> logins = events.StructuredContent!.Value
        .GetProperty("events")
        .EnumerateArray()
        .Select(DescribeLogin);
    Console.WriteLine($"get_events: {string.Join(", ", logins)}");
}

async Task PrintFaultRulesAsync()
{
    CallToolResult faults = await surl.CallToolAsync("list_faults", new Dictionary<string, object?> { ["server_id"] = serverId });
    foreach (JsonElement rule in faults.StructuredContent!.Value.GetProperty("faults").EnumerateArray())
    {
        Console.WriteLine($"list_faults: {rule.GetProperty("fault_id")} remaining {rule.GetProperty("remaining")}");
    }
}

static string DescribeLogin(JsonElement loginJudged)
{
    if (loginJudged.GetProperty("is_accepted").GetBoolean())
    {
        return "accepted";
    }

    if (loginJudged.GetProperty("is_refused_by_fault").GetBoolean())
    {
        return "refused by the rule";
    }

    return "refused";
}

static string YesOrNo(bool isTrue) => isTrue ? "yes" : "no";

// curl-mcp answers in text, as JSON.
static JsonElement ParseToolAnswer(CallToolResult result) =>
    JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text).RootElement;

// One stream of the curl tool's answer, line by line, without line ends.
static IEnumerable<string> Lines(JsonElement answer, string stream)
{
    string content = answer.GetProperty(stream).GetProperty("content").GetString() ?? "";
    return content
        .Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.TrimEnd('\r'));
}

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
