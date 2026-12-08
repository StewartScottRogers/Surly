// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts a surl-mcp server that takes AWS Signature Version 4 alone, and signs requests to
// it through curl-mcp.
// Run: dotnet run sign.cs [-- fetch|wrong|unknown|unsigned|password|scope|missing|events|default|default-wrong]
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string UsEastS3Scope = "aws:amz:us-east-1:s3";

string scenario = args.Length > 0 ? args[0] : "fetch";
bool shouldOfferOtherLogins = scenario.StartsWith("default");

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// One account, an access key ID and its secret key; SigV4 alone, unless the scenario starts "default".
var serverArguments = new List<string> { "--user", "AKIAEXAMPLE:topsecret" };
if (!shouldOfferOtherLogins)
{
    serverArguments.AddRange(["--auth", "aws-sigv4"]);
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["arguments"] = serverArguments,
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
string fileUrl = serverUrl + "hello.txt";

switch (scenario)
{
    case "fetch":
        Console.Write(await CurlAsync("-s", "--aws-sigv4", UsEastS3Scope, "-u", "AKIAEXAMPLE:topsecret", fileUrl));
        break;
    case "wrong":
        Console.WriteLine(await StatusAsync("AKIAEXAMPLE:wrong"));
        break;
    case "unknown":
        Console.WriteLine(await StatusAsync("NOBODY:topsecret"));
        break;
    case "unsigned":
        await ShowUnsignedRequestAsync();
        break;
    case "password":
        await ShowPasswordLoginsAsync();
        break;
    case "scope":
        Console.WriteLine(await StatusAsync("AKIAEXAMPLE:topsecret", "aws:amz:eu-west-1:ec2"));
        break;
    case "missing":
        Console.WriteLine(await StatusAsync("AKIAEXAMPLE:topsecret", path: "missing.txt"));
        break;
    case "events":
        await ShowLoginEventsAsync();
        break;
    case "default":
        Console.WriteLine(await StatusAsync("AKIAEXAMPLE:topsecret"));
        break;
    case "default-wrong":
        await ShowWrongSecretWithOtherLoginsOfferedAsync();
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

// curl-mcp's transfer tool sends no login at all: the answer is the status and the headers.
async Task ShowUnsignedRequestAsync()
{
    CallToolResult result = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = fileUrl });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);

    int statusCode = answer.RootElement.GetProperty("statusCode").GetInt32();
    int challengeCount = answer.RootElement
        .GetProperty("headers")
        .EnumerateArray()
        .Count(header => header.GetProperty("name").GetString()!.Equals("WWW-Authenticate", StringComparison.OrdinalIgnoreCase));
    Console.WriteLine($"{statusCode}; challenges: {challengeCount}");
}

// The right secret sent as a password, with Basic and then with Digest.
async Task ShowPasswordLoginsAsync()
{
    string basicStatus = await CurlAsync("-s", "-o", "hello.out", "-w", "%{http_code}", "-u", "AKIAEXAMPLE:topsecret", fileUrl);
    Console.WriteLine($"Basic: {basicStatus}");

    string digestStatus = await CurlAsync("-s", "-o", "hello.out", "-w", "%{http_code}", "--digest", "-u", "AKIAEXAMPLE:topsecret", fileUrl);
    Console.WriteLine($"Digest: {digestStatus}");
}

async Task ShowLoginEventsAsync()
{
    await StatusAsync("AKIAEXAMPLE:topsecret");
    await StatusAsync("AKIAEXAMPLE:wrong");

    CallToolResult result = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
    });
    JsonElement loginEvents = result.StructuredContent!.Value.GetProperty("events");
    foreach (JsonElement loginEvent in loginEvents.EnumerateArray())
    {
        string mechanism = loginEvent.GetProperty("mechanism").GetString()!;
        string account = loginEvent.GetProperty("account").GetString()!;
        bool isAccepted = loginEvent.GetProperty("is_accepted").GetBoolean();
        string verdict = isAccepted ? "accepted" : "refused";
        Console.WriteLine($"{mechanism} {account}: {verdict}");
    }
}

// -D - writes the status line and headers to standard output; the body goes to hello.out.
async Task ShowWrongSecretWithOtherLoginsOfferedAsync()
{
    string head = await CurlAsync("-s", "-D", "-", "-o", "hello.out", "--aws-sigv4", UsEastS3Scope, "-u", "AKIAEXAMPLE:wrong", fileUrl);
    string statusLine = head.Split("\r\n")[0];
    bool hasDigestChallenge = head.Contains("WWW-Authenticate: Digest");
    Console.WriteLine($"{statusLine}; Digest challenge: {hasDigestChallenge}");
}

// curl-mcp's curl tool with the arguments given; the answer is what curl wrote to standard output.
async Task<string> CurlAsync(params string[] arguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = arguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    return answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString()!;
}

// A signed request for a path; the answer is the status code.
async Task<string> StatusAsync(string login, string scope = UsEastS3Scope, string path = "hello.txt")
{
    return await CurlAsync("-s", "-o", "hello.out", "-w", "%{http_code}", "--aws-sigv4", scope, "-u", login, serverUrl + path);
}
