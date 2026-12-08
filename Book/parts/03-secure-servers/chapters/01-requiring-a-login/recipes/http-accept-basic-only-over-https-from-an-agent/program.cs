// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts a server that offers Basic alone, over HTTPS and plain HTTP, with surl-mcp, and logs in
// to both with curl-mcp, over the official MCP SDK. Run: dotnet run program.cs
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string ChallengeHeaderPrefix = "WWW-Authenticate: ";
const string HeadAndBodySeparator = "\r\n\r\n";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. server.pem and
// server.key, the certificate and key for 127.0.0.1, are in it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl-mcp: one server, an https and an http listener, one account, Basic the only method.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "https://127.0.0.1:0", "http://127.0.0.1:0" },
    ["arguments"] = new[] { "--cert", "server.pem", "--key", "server.key", "--auth", "basic", "--user", "alice:s3cret" },
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
JsonElement boundUrls = started.StructuredContent!.Value.GetProperty("bound_urls");
string httpsFileUrl = boundUrls[0].GetString()! + "hello.txt";
string httpFileUrl = boundUrls[1].GetString()! + "hello.txt";

await ShowLoginAttemptAsync("https, right password", httpsFileUrl, "--cacert", "server.pem", "-u", "alice:s3cret");
await ShowLoginAttemptAsync("https, wrong password", httpsFileUrl, "--cacert", "server.pem", "-u", "alice:guess");
await ShowLoginAttemptAsync("https, no login", httpsFileUrl, "--cacert", "server.pem");
await ShowLoginAttemptAsync("https, Digest", httpsFileUrl, "--cacert", "server.pem", "--digest", "-u", "alice:s3cret");
await ShowLoginAttemptAsync("http, right password", httpFileUrl, "-u", "alice:s3cret");
await ShowLoginAttemptAsync("http, wrong password", httpFileUrl, "-u", "alice:guess");
await ShowLoginAttemptAsync("http, no login", httpFileUrl);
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

// One line per attempt: the status, the WWW-Authenticate headers between brackets, and the body if it was 200.
// A refusal's body is one line naming its status, so only a 200's body is printed.
async Task ShowLoginAttemptAsync(string label, string url, params string[] curlArguments)
{
    string answer = await FetchWithHeadersAsync(url, curlArguments);
    string[] answerParts = answer.Split(HeadAndBodySeparator, 2);
    string[] headLines = answerParts[0].Split("\r\n");

    string statusCode = headLines[0].Split(' ')[1];
    IEnumerable<string> challenges = headLines
        .Where(line => line.StartsWith(ChallengeHeaderPrefix))
        .Select(line => line[ChallengeHeaderPrefix.Length..]);
    string offeredMethods = string.Join("; ", challenges);

    bool wasFileServed = statusCode == "200";
    string printedBody = wasFileServed ? answerParts[1] : "";
    Console.WriteLine($"{label}: {statusCode} [{offeredMethods}] {printedBody}".TrimEnd());
}

// curl-mcp's curl tool runs curl's own arguments. -i puts the status line and headers before the body;
// --http1.1 keeps the header names as the server wrote them. The answer is JSON in text.
async Task<string> FetchWithHeadersAsync(string url, string[] curlArguments)
{
    string[] allArguments = new[] { "-s", "-i", "--http1.1" }
        .Concat(curlArguments)
        .Append(url)
        .ToArray();
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = allArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    return answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString()!;
}
