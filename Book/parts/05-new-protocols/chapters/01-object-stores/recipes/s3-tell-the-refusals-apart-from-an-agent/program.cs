// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent produces each S3 refusal on purpose with surl-mcp and curl-mcp, names each from curl's error,
// and reads from the server which logins it judged. Over the official MCP SDK. Run: dotnet run program.cs
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. server.pem, server.key
// (a certificate and key for 127.0.0.1 and every bucket host name) and note.txt are in it.
string thisFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

(string strictServerId, int strictPort) = await StartBucketServerAsync();
(_, int openPort) = await StartBucketServerAsync("--allow-anonymous", "--allow-uploads");

const string AccessKey = "AKIAIOSFODNN7EXAMPLE";
await FetchAsync("unsigned", strictPort, "s3://photos/hello.txt");
await FetchAsync("unknown key", strictPort, "s3://photos/hello.txt", "-u", "AKIAOTHEREXAMPLE:s3cret");
await FetchAsync("wrong secret", strictPort, "s3://photos/hello.txt", "-u", $"{AccessKey}:wrong");
await FetchAsync("signed", strictPort, "s3://photos/hello.txt", "-u", $"{AccessKey}:s3cret");
await FetchAsync("signed put", strictPort, "s3://photos/note.txt", "-u", $"{AccessKey}:s3cret", "-T", "note.txt");
await FetchAsync("signed listing", strictPort, "s3://photos/", "-u", $"{AccessKey}:s3cret");
await FetchAsync("missing key", strictPort, "s3://photos/missing.txt", "-u", $"{AccessKey}:s3cret");
await FetchAsync("missing bucket", strictPort, "s3://videos/hello.txt", "-u", $"{AccessKey}:s3cret");
await FetchAsync("anonymous read", openPort, "s3://photos/hello.txt");
await FetchAsync("anonymous write", openPort, "s3://photos/note.txt", "-T", "note.txt");
await FetchAsync("anonymous unknown key", openPort, "s3://photos/hello.txt", "-u", "AKIAOTHEREXAMPLE:s3cret");
await FetchAsync("anonymous wrong secret", openPort, "s3://photos/hello.txt", "-u", $"{AccessKey}:wrong");

// surl-mcp keeps what the server judged. An unsigned request carries no login, so it is never judged;
// the other two are, each against the access key it named.
await ShowTheJudgedLoginsAsync(strictServerId);
return 0;

async Task<McpClient> StartHostAsync(string command, string rootVariable)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = thisFolder },
    });
    return await McpClient.CreateAsync(transport);
}

// surl-mcp: two servers on one object each, in memory. The strict one has one account and nothing loosened;
// the open one adds --allow-anonymous and --allow-uploads, to show that an unsigned put is still refused.
async Task<(string Id, int Port)> StartBucketServerAsync(params string[] moreArguments)
{
    string[] serverArguments = new[] { "--cert", "server.pem", "--key", "server.key", "--user", "AKIAIOSFODNN7EXAMPLE:s3cret" }
        .Concat(moreArguments)
        .ToArray();
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "s3://127.0.0.1:0" },
        ["arguments"] = serverArguments,
        ["files"] = new Dictionary<string, string> { ["photos/hello.txt"] = "hello from surl\n" },
    });
    JsonElement answer = started.StructuredContent!.Value;
    string serverId = answer.GetProperty("server_id").GetString()!;
    var boundUrl = new Uri(answer.GetProperty("bound_urls")[0].GetString()!);
    return (serverId, boundUrl.Port);
}

async Task ShowTheJudgedLoginsAsync(string serverId)
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
    });
    foreach (JsonElement judged in events.StructuredContent!.Value.GetProperty("events").EnumerateArray())
    {
        string account = judged.GetProperty("account").GetString()!;
        bool isAccepted = judged.GetProperty("is_accepted").GetBoolean();
        string verdict = isAccepted ? "accepted" : "refused";
        Console.WriteLine($"login_judged: {account} {verdict}");
    }
}

// curl-mcp's curl tool runs curl's own arguments and answers in text, as JSON. --connect-to sends the
// connection to the server whatever bucket host the URL names; --cacert trusts its certificate. The program
// prints curl's exit code, then the body, or the status and the S3 error code and message.
async Task FetchAsync(string label, int port, string url, params string[] moreArguments)
{
    string[] curlArguments = new[] { "-sS", "--cacert", "server.pem", "--connect-to", $"::127.0.0.1:{port}" }
        .Concat(moreArguments)
        .Append(url)
        .ToArray();
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    JsonElement outcome = answer.RootElement;
    int exitCode = outcome.GetProperty("exitCode").GetInt32();
    string standardOutput = outcome.GetProperty("standardOutput").GetProperty("content").GetString()!.Replace("\r", "");
    string standardError = outcome.GetProperty("standardError").GetProperty("content").GetString()!;
    if (exitCode == 0)
    {
        Console.WriteLine($"{label}: exit 0 {standardOutput.TrimEnd()}");
        return;
    }

    Match refusal = Regex.Match(standardError, @"returned error (\d+): (\w+): ([^\r\n]*)");
    string status = refusal.Groups[1].Value;
    string errorCode = refusal.Groups[2].Value;
    string errorMessage = refusal.Groups[3].Value;
    Console.WriteLine($"{label}: exit {exitCode} {status} {errorCode} ({errorMessage})");
}
