// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts an SFTP server through surl-mcp that refuses the first login attempts, uploads
// to it through curl-mcp's curl tool, and reads back the file, the logins judged and the rule.
// Run: dotnet run refuse-first-login.cs -- <case>
//   solution        refuse two attempts; curl --retry 1 --retry-all-errors
//   retry-alone     refuse two attempts; curl --retry 1 without --retry-all-errors
//   one-attempt     refuse one attempt; curl with no retry
//   wrong-password  refuse two attempts; curl --retry 1 --retry-all-errors with a wrong password
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "solution";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl --throwaway-hostkey --user alice:s3cret --allow-uploads --fault "refuse-login;times=N" sftp://127.0.0.1:0
string refusalCount = scenario == "one-attempt" ? "1" : "2";
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "sftp://127.0.0.1:0" },
    ["arguments"] = new[]
    {
        "--throwaway-hostkey", "--user", "alice:s3cret", "--allow-uploads",
        "--fault", "refuse-login;times=" + refusalCount,
    },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

await UploadTheReleaseAsync();
await PrintWhatTheServerStoredAsync();
await PrintEveryLoginJudgedAsync();
await PrintWhatIsLeftOfTheRuleAsync();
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

// The deploy step: curl's own arguments; release.txt is a file in this folder.
async Task UploadTheReleaseAsync()
{
    string[] retryArguments = scenario switch
    {
        "solution" or "wrong-password" => ["--retry", "1", "--retry-all-errors", "--retry-delay", "1"],
        "retry-alone" => ["--retry", "1", "--retry-delay", "1"],
        _ => [],
    };
    string password = scenario == "wrong-password" ? "wrong" : "s3cret";
    string[] curlArguments =
    [
        "-sS", "-k", "-u", "alice:" + password, .. retryArguments,
        "-w", "%{num_retries}", "-T", "release.txt", serverUrl + "release.txt",
    ];
    CallToolResult uploaded = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });

    string answerText = uploaded.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    JsonElement root = answer.RootElement;
    string retriesMade = StreamContent(root, "standardOutput");
    string toolErrorWord = uploaded.IsError == true ? "yes" : "no";
    Console.WriteLine($"curl: exitCode {root.GetProperty("exitCode")}, retries {retriesMade}, tool error {toolErrorWord}");

    string firstErrorLine = StreamContent(root, "standardError").Split('\n')[0].Trim();
    Console.WriteLine($"curl stderr: {firstErrorLine}");
}

// read_file: what the server stored.
async Task PrintWhatTheServerStoredAsync()
{
    CallToolResult read = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/release.txt",
    });
    if (read.IsError == true)
    {
        Console.WriteLine($"read_file: {read.Content.OfType<TextContentBlock>().Single().Text}");
        return;
    }

    string storedText = read.StructuredContent!.Value.GetProperty("text").GetString()!;
    Console.WriteLine($"read_file: {storedText.TrimEnd('\n')}");
}

// get_events: every login the server judged, in order.
async Task PrintEveryLoginJudgedAsync()
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
    });
    foreach (JsonElement login in events.StructuredContent!.Value.GetProperty("events").EnumerateArray())
    {
        string mechanism = login.GetProperty("mechanism").GetString()!;
        string account = login.GetProperty("account").GetString()!;
        Console.WriteLine($"login_judged: exchange {login.GetProperty("exchange_id")}, {mechanism} {account}, {VerdictOf(login)}");
    }
}

// list_faults: what is left of the rule.
async Task PrintWhatIsLeftOfTheRuleAsync()
{
    CallToolResult faults = await surl.CallToolAsync("list_faults", new Dictionary<string, object?> { ["server_id"] = serverId });
    JsonElement rule = faults.StructuredContent!.Value.GetProperty("faults")[0];
    string ruleItem = rule.GetProperty("item").GetString()!;
    string remaining = rule.GetProperty("remaining").GetRawText();
    Console.WriteLine($"list_faults: {ruleItem} remaining {remaining}");
}

// One stream of the curl tool's answer, trimmed; a stream the answer leaves null is empty.
static string StreamContent(JsonElement root, string streamName)
{
    JsonElement stream = root.GetProperty(streamName);
    if (stream.ValueKind == JsonValueKind.Null)
    {
        return "";
    }

    return stream.GetProperty("content").GetString()!.Trim();
}

static string VerdictOf(JsonElement login)
{
    if (login.GetProperty("is_accepted").GetBoolean())
    {
        return "accepted";
    }

    if (login.GetProperty("is_refused_by_fault").GetBoolean())
    {
        return "refused by the rule";
    }

    return "refused";
}
