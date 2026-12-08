// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent logs in to Cloud Storage with an HMAC key and with an OAuth token, refuses the wrong ones, and finds that
// writes need --allow-uploads, with surl-mcp and curl-mcp over the official MCP SDK. Run: dotnet run program.cs
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. server.pem, server.key
// (a certificate and key for 127.0.0.1 and Google's storage host) and note.txt are in it.
string thisFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

(string readOnlyServerId, int readOnlyPort) = await StartStorageServerAsync();
(string writableServerId, int writablePort) = await StartStorageServerAsync("--allow-uploads");

const string HelloObject = "gs://photos/hello.txt";
await FetchAsync("hmac", readOnlyPort, HelloObject, HmacKey("s3cret"));
await FetchAsync("bearer", readOnlyPort, HelloObject, OAuthToken("ya29.t0ken"));
await FetchAsync("wrong secret", readOnlyPort, HelloObject, HmacKey("wrong"));
await FetchAsync("unknown key", readOnlyPort, HelloObject, ["-u", "GOOGOTHERKEY:s3cret"]);
await FetchAsync("unknown token", readOnlyPort, HelloObject, OAuthToken("ya29.other"));
await FetchAsync("no login", readOnlyPort, HelloObject);
await FetchAsync("uploads off hmac", readOnlyPort, "gs://photos/note.txt", [.. HmacKey("s3cret"), "-T", "note.txt"]);
await FetchAsync("uploads off bearer", readOnlyPort, "gs://photos/note.txt", [.. OAuthToken("ya29.t0ken"), "-T", "note.txt"]);
await FetchAsync("uploads on hmac", writablePort, "gs://photos/note.txt", [.. HmacKey("s3cret"), "-T", "note.txt"]);
await FetchAsync("uploads on bearer", writablePort, "gs://photos/token.txt", [.. OAuthToken("ya29.t0ken"), "-T", "note.txt"]);

// surl-mcp reads back what the servers hold: the accepted puts are objects, the refused one left none.
await ShowWhatIsStoredAsync("writable", writableServerId, "/photos/note.txt");
await ShowWhatIsStoredAsync("writable", writableServerId, "/photos/token.txt");
await ShowWhatIsStoredAsync("main", readOnlyServerId, "/photos/note.txt");

// surl-mcp keeps what the server judged. A request with no login names no account, so it is never judged;
// the others are, each against the name it carried (a token is judged as the account "bearer token").
await ShowTheJudgedLoginsAsync(readOnlyServerId);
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

// surl-mcp: two servers on one object each, in memory. Both hold an HMAC key pair and, under an empty name,
// an OAuth token; the writable one adds --allow-uploads.
async Task<(string Id, int Port)> StartStorageServerAsync(params string[] moreArguments)
{
    string[] serverArguments = new[] { "--cert", "server.pem", "--key", "server.key", "--user", "GOOGTESTKEY:s3cret", "--user", ":ya29.t0ken" }
        .Concat(moreArguments)
        .ToArray();
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "gs://127.0.0.1:0" },
        ["arguments"] = serverArguments,
        ["files"] = new Dictionary<string, string> { ["photos/hello.txt"] = "hello from surl\n" },
    });
    JsonElement answer = started.StructuredContent!.Value;
    string serverId = answer.GetProperty("server_id").GetString()!;
    var boundUrl = new Uri(answer.GetProperty("bound_urls")[0].GetString()!);
    return (serverId, boundUrl.Port);
}

string[] HmacKey(string secret)
{
    return ["-u", $"GOOGTESTKEY:{secret}"];
}

string[] OAuthToken(string token)
{
    return ["--oauth2-bearer", token];
}

// curl-mcp's curl tool runs curl's own arguments and answers in text, as JSON. --connect-to sends the
// connection to the server whatever host the URL names; --cacert trusts its certificate. The program prints
// curl's exit code, then the body, or the status and the error code from standard error.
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

    Match statusAndErrorCode = Regex.Match(standardError, @"returned error (\d+): (\w+)");
    string status = statusAndErrorCode.Groups[1].Value;
    string errorCode = statusAndErrorCode.Groups[2].Value;
    Console.WriteLine($"{label}: exit {exitCode} {status} {errorCode}");
}

// surl-mcp's read_file answers the text of a file in the served store, or an error when there is none.
async Task ShowWhatIsStoredAsync(string label, string serverId, string path)
{
    CallToolResult read = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = path,
    });
    bool isMissing = read.IsError == true;
    if (isMissing)
    {
        Console.WriteLine($"stored {label} {path}: nothing");
        return;
    }

    string storedText = read.StructuredContent!.Value.GetProperty("text").GetString()!.TrimEnd();
    Console.WriteLine($"stored {label} {path}: {storedText}");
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
        Console.WriteLine($"login_judged: [{account}] {verdict}");
    }
}
