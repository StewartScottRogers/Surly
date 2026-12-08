// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs an origin with its own account and two proxies with a proxy account (surl-mcp),
// logs in to each hop with curl-mcp, and reads back which logins the server judged.
// Run: dotnet run proxy-login.cs -- <case>
//   fetch         Digest to the proxy and Digest to the origin, with the curl tool (the default)
//   no-login      transfer through the proxy with no login: the 407 and what it offers
//   wrong         a wrong proxy password
//   basic-http    transfer with the login in the proxy URL, which sends Basic
//   https-offers  no proxy login to the https proxy: what its 407 offers
//   basic-https   Basic to the https proxy
//   plaintext     Basic to an http proxy started with --allow-plaintext-auth
//   swapped       the origin's account at the proxy, then the proxy's account at the origin
//   events        the logins each listener judged during a fetch
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "fetch";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// One server: the origin with account web, an http and an https proxy sharing proxy account app.
List<string> surlArguments =
[
    "--user", "web:site-pw",
    "--proxy", "http://127.0.0.1:0",
    "--proxy", "https://127.0.0.1:0",
    "--cert", "server.pem", "--key", "server.key",
    "-U", "app:proxy-pw",
];
if (scenario == "plaintext")
{
    surlArguments.Add("--allow-plaintext-auth");
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["arguments"] = surlArguments,
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
JsonElement boundUrls = startedServer.GetProperty("bound_urls");
string originUrl = boundUrls[0].GetString()!;
string httpProxyUrl = boundUrls[1].GetString()!;
string httpsProxyUrl = boundUrls[2].GetString()!;
string fileUrl = originUrl + "hello.txt";

switch (scenario)
{
    case "fetch":
        Console.WriteLine(await RunCurlAsync("-s", "-x", httpProxyUrl, "--proxy-digest", "-U", "app:proxy-pw", "--digest", "-u", "web:site-pw", fileUrl));
        break;
    case "no-login":
        await TransferThroughProxyAsync(httpProxyUrl);
        break;
    case "basic-http":
        // transfer has a proxy field but no proxy login: a user and password in the proxy URL go as Basic.
        await TransferThroughProxyAsync(httpProxyUrl.Replace("http://", "http://app:proxy-pw@"));
        break;
    case "wrong":
        Console.WriteLine(await RunCurlAsync("-s", "-o", "out.txt", "-w", "%{http_code}", "-x", httpProxyUrl, "--proxy-digest", "-U", "app:guess", "--digest", "-u", "web:site-pw", fileUrl));
        break;
    case "https-offers":
        await ShowWhatTheHttpsProxyOffersAsync();
        break;
    case "basic-https":
        Console.WriteLine(await RunCurlAsync("-s", "--proxy-cacert", "server.pem", "-x", httpsProxyUrl, "-U", "app:proxy-pw", "--digest", "-u", "web:site-pw", fileUrl));
        break;
    case "plaintext":
        Console.WriteLine(startedServer.GetProperty("log_lines")[0].GetString());
        Console.WriteLine(await RunCurlAsync("-s", "-x", httpProxyUrl, "-U", "app:proxy-pw", "--digest", "-u", "web:site-pw", fileUrl));
        break;
    case "swapped":
        await ShowSwappedAccountsAsync();
        break;
    case "events":
        await RunCurlAsync("-s", "-o", "out.txt", "-x", httpProxyUrl, "--proxy-digest", "-U", "app:proxy-pw", "--digest", "-u", "web:site-pw", fileUrl);
        await ShowJudgedLoginsAsync("proxy", httpProxyUrl);
        await ShowJudgedLoginsAsync("origin", originUrl);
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

// The curl tool takes curl's own words and answers in text, as JSON: the exit code and standard output.
async Task<string> RunCurlAsync(params string[] curlWords)
{
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlWords });
    JsonElement run = ParseTextAnswer(ran);
    string standardOutput = run.GetProperty("standardOutput").GetProperty("content").GetString()!;
    return $"exitCode {run.GetProperty("exitCode")}: {standardOutput.TrimEnd()}";
}

async Task TransferThroughProxyAsync(string proxyUrl)
{
    CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?>
    {
        ["url"] = fileUrl,
        ["proxy"] = proxyUrl,
    });
    JsonElement answer = ParseTextAnswer(fetched);
    string toolError = fetched.IsError == true ? "yes" : "no";
    Console.WriteLine($"statusCode: {answer.GetProperty("statusCode")}, failure: {answer.GetProperty("failure").GetRawText()}, tool error: {toolError}");

    IEnumerable<string> offers = answer
        .GetProperty("headers")
        .EnumerateArray()
        .Where(header => header.GetProperty("name").GetString() == "Proxy-Authenticate")
        .Select(header => DescribeOffer(header.GetProperty("value").GetString()!));
    foreach (string offer in offers)
    {
        Console.WriteLine($"offers: {offer}");
    }
}

// -D - puts the answer's headers in standard output; --proxy-cacert trusts the proxy's certificate.
async Task ShowWhatTheHttpsProxyOffersAsync()
{
    const string challengePrefix = "Proxy-Authenticate: ";
    string curlAnswer = await RunCurlAsync("-s", "-o", "out.txt", "-D", "-", "--proxy-cacert", "server.pem", "-x", httpsProxyUrl, fileUrl);
    string[] headerLines = curlAnswer.Split("\r\n");
    Console.WriteLine(headerLines[0]);

    IEnumerable<string> challenges = headerLines
        .Where(line => line.StartsWith(challengePrefix))
        .Select(line => line[challengePrefix.Length..]);
    foreach (string challenge in challenges)
    {
        Console.WriteLine($"offers: {DescribeOffer(challenge)}");
    }
}

async Task ShowSwappedAccountsAsync()
{
    string originAccountAtProxy = await RunCurlAsync("-s", "-o", "out.txt", "-w", "%{http_code}", "-x", httpProxyUrl, "--proxy-digest", "-U", "web:site-pw", "--digest", "-u", "web:site-pw", fileUrl);
    Console.WriteLine("origin account at the proxy: " + originAccountAtProxy);

    string proxyAccountAtOrigin = await RunCurlAsync("-s", "-o", "out.txt", "-w", "%{http_code}", "-x", httpProxyUrl, "--proxy-digest", "-U", "app:proxy-pw", "--digest", "-u", "app:proxy-pw", fileUrl);
    Console.WriteLine("proxy account at the origin: " + proxyAccountAtOrigin);
}

// surl-mcp get_events: the login_judged events one listener kept.
async Task ShowJudgedLoginsAsync(string listenerName, string listenUrl)
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
        ["listen_url"] = listenUrl,
    });
    JsonElement judgedLogins = events.StructuredContent!.Value.GetProperty("events");
    foreach (JsonElement judgedLogin in judgedLogins.EnumerateArray())
    {
        string mechanism = judgedLogin.GetProperty("mechanism").GetString()!;
        string account = judgedLogin.GetProperty("account").GetString()!;
        string verdict = judgedLogin.GetProperty("is_accepted").GetBoolean() ? "accepted" : "refused";
        Console.WriteLine($"{listenerName}: {mechanism} {account} {verdict}");
    }
}

// "Digest realm=..., algorithm=SHA-256, ..." becomes "Digest SHA-256"; "Basic realm=..." becomes "Basic".
static string DescribeOffer(string challenge)
{
    const string algorithmMarker = "algorithm=";
    string authenticationScheme = challenge.Split(' ')[0];
    int algorithmPosition = challenge.IndexOf(algorithmMarker);
    if (algorithmPosition < 0)
    {
        return authenticationScheme;
    }

    string algorithm = challenge[(algorithmPosition + algorithmMarker.Length)..].Split(',')[0];
    return $"{authenticationScheme} {algorithm}";
}

// curl-mcp answers in text, as JSON.
static JsonElement ParseTextAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
