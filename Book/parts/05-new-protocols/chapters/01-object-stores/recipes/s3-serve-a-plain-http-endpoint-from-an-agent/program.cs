// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent serves S3 as plain HTTP with surl-mcp and reaches it over http:// with curl-mcp, signed, over the
// official MCP SDK. Run: dotnet run program.cs
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. up.txt is in it.
string thisFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

(string readOnlyServerId, int readOnlyPort, string[] startUpLines) = await StartPlainHttpServerAsync("--s3-plaintext");
(string writableServerId, int writablePort, _) = await StartPlainHttpServerAsync("--s3-plaintext", "--allow-uploads");
string warning = startUpLines.First(line => line.Contains("--s3-plaintext"));
Console.WriteLine($"warning: {warning}");

await ShowThatAnS3ListenerWithoutACertificateIsRefusedAsync();

const string AccessKey = "AKIAIOSFODNN7EXAMPLE";
await FetchAsync("signed", PathStyleUrl(readOnlyPort, "photos/hello.txt"), SigV4Login(AccessKey, "s3cret"));
// An SDK that puts the bucket in the host name: --connect-to sends the connection to the server.
await FetchAsync("virtual host", "http://photos.s3.us-east-1.amazonaws.com/hello.txt", [.. SigV4Login(AccessKey, "s3cret"), "--connect-to", $"::127.0.0.1:{readOnlyPort}"]);
await FetchAsync("unsigned", PathStyleUrl(readOnlyPort, "photos/hello.txt"));
await FetchAsync("wrong secret", PathStyleUrl(readOnlyPort, "photos/hello.txt"), SigV4Login(AccessKey, "wrong"));
await FetchAsync("unknown key", PathStyleUrl(readOnlyPort, "photos/hello.txt"), SigV4Login("AKIAOTHEREXAMPLE", "s3cret"));
await FetchAsync("missing key", PathStyleUrl(readOnlyPort, "photos/missing.txt"), SigV4Login(AccessKey, "s3cret"));
await FetchAsync("uploads off", PathStyleUrl(readOnlyPort, "photos/up.txt"), [.. SigV4Login(AccessKey, "s3cret"), "-T", "up.txt"]);
await FetchAsync("uploads on", PathStyleUrl(writablePort, "photos/up.txt"), [.. SigV4Login(AccessKey, "s3cret"), "-T", "up.txt"]);
// curl's own s3:// URL is TLS from the first byte, so it cannot talk to the plain-HTTP listener.
await FetchAsync("s3 url", "s3://photos/hello.txt", ["-u", "AKIAIOSFODNN7EXAMPLE:s3cret", "--connect-to", $"::127.0.0.1:{readOnlyPort}"]);

// surl-mcp reads back what the servers hold: the accepted put is an object, the refused one left none.
await ShowWhatIsStoredAsync("writable", writableServerId, "/photos/up.txt");
await ShowWhatIsStoredAsync("main", readOnlyServerId, "/photos/up.txt");

// surl-mcp keeps what the server judged. An unsigned request carries no login, so it is never judged.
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

// surl-mcp: two servers on one object each, in memory, with --s3-plaintext and no certificate. The writable
// one also allows uploads. start_server answers with the lines surl wrote on start, the warning among them.
async Task<(string Id, int Port, string[] Lines)> StartPlainHttpServerAsync(params string[] moreArguments)
{
    string[] serverArguments = new[] { "--user", "AKIAIOSFODNN7EXAMPLE:s3cret" }
        .Concat(moreArguments)
        .ToArray();
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "s3://127.0.0.1:0" },
        ["arguments"] = serverArguments,
        ["files"] = new Dictionary<string, string> { ["photos/hello.txt"] = "hello from surl\n" },
    });
    JsonElement answer = started.StructuredContent!.Value;
    string[] logLines = answer.GetProperty("log_lines")
        .EnumerateArray()
        .Select(line => line.GetString()!)
        .ToArray();
    string serverId = answer.GetProperty("server_id").GetString()!;
    var boundUrl = new Uri(answer.GetProperty("bound_urls")[0].GetString()!);
    return (serverId, boundUrl.Port, logLines);
}

// Without --s3-plaintext the same listen URL, with no certificate, is refused, a tool error that names surl's exit code.
async Task ShowThatAnS3ListenerWithoutACertificateIsRefusedAsync()
{
    CallToolResult refused = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "s3://127.0.0.1:0" },
        ["arguments"] = new[] { "--user", "AKIAIOSFODNN7EXAMPLE:s3cret" },
    });
    string surlExitCode = "none";
    if (refused.StructuredContent?.TryGetProperty("exit_code", out JsonElement exitCode) == true)
    {
        surlExitCode = exitCode.ToString();
    }

    IEnumerable<string> refusalTexts = refused.Content
        .OfType<TextContentBlock>()
        .Select(block => block.Text);
    string reason = Regex.Match(string.Join(' ', refusalTexts), @"needs a certificate").Value;
    Console.WriteLine($"no certificate: tool error {refused.IsError}, exit {surlExitCode}, {reason}");
}

string[] SigV4Login(string accessKey, string secret)
{
    return ["--aws-sigv4", "aws:amz:us-east-1:s3", "-u", $"{accessKey}:{secret}"];
}

// An http:// URL on the loopback address, path style: the bucket is the first segment of the path.
string PathStyleUrl(int port, string path)
{
    return $"http://127.0.0.1:{port}/{path}";
}

// curl-mcp's curl tool runs curl's own arguments and answers in text, as JSON. Over http:// a refusal is a
// response, so curl exits 0 and the S3 error code is in the XML body on standard output.
async Task FetchAsync(string label, string url, params string[] moreArguments)
{
    string[] curlArguments = new[] { "-sS" }
        .Concat(moreArguments)
        .Append(url)
        .ToArray();
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    JsonElement outcome = answer.RootElement;
    int exitCode = outcome.GetProperty("exitCode").GetInt32();
    string standardOutput = outcome.GetProperty("standardOutput").GetProperty("content").GetString()!.Replace("\r", "");
    string standardError = outcome.GetProperty("standardError").GetProperty("content").GetString()!;
    if (exitCode != 0)
    {
        string curlError = Regex.Match(standardError, @"^curl: \(\d+\)").Value;
        Console.WriteLine($"{label}: exit {exitCode} {curlError}");
        return;
    }

    Match errorCode = Regex.Match(standardOutput, @"<Code>(\w+)</Code>");
    string shown = errorCode.Success ? errorCode.Groups[1].Value : standardOutput.TrimEnd();
    Console.WriteLine($"{label}: exit 0 {shown}");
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
        Console.WriteLine($"login_judged: {account} {verdict}");
    }
}
