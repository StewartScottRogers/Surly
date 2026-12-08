// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent shows that surl-mcp's XMPP server requires TLS before a login, using the curl tool for every client, over the
// official MCP SDK. Run: dotnet run program.cs -- <case>
//   solution       the curl tool upgrades with STARTTLS, logs in and asks the server's disco info (the default)
//   offered        a raw client sends its stream header: what does the server offer?
//   early          a raw client sends a PLAIN login before STARTTLS
//   xmpps          the curl tool over xmpps://
//   untrusted      the curl tool without the certificate
//   wrong          a wrong password
//   no-login       no login
//   no-cert        a server with no certificate and no loosening
//   plain-offered  a server with --allow-plaintext-auth and no certificate: what does it offer?
//   plain-login    the same server accepts a PLAIN login in clear
//   plain-curl     the same server, the curl tool with no TLS
//   plain-wrong    the same server, a wrong password
//   recorded       what the server recorded of a STARTTLS login
//   recorded-early what the server recorded of a login before STARTTLS
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string caseName = args.Length > 0 ? args[0] : "solution";
bool isPlaintextServer = caseName.StartsWith("plain-");
bool hasNoCertificate = caseName == "no-cert";
bool hasCertificate = !isPlaintextServer && !hasNoCertificate;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
string certificateFile = Path.Combine(workingFolder, "server.pem");
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = ListenUrls(),
    ["arguments"] = ServerArguments(),
});
if (hasNoCertificate)
{
    PrintStartRefusal(started);
    return 0;
}

JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string xmppUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
string xmppsUrl = hasCertificate ? startedServer.GetProperty("bound_urls")[1].GetString()! : "";

await RunCaseAsync();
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

// The server: an account and, unless it is the plaintext one, a certificate and an xmpps listen URL beside xmpp.
List<string> ListenUrls()
{
    var listenUrls = new List<string> { "xmpp://127.0.0.1:0" };
    if (hasCertificate)
    {
        listenUrls.Add("xmpps://127.0.0.1:0");
    }

    return listenUrls;
}

List<string> ServerArguments()
{
    var serverArguments = new List<string> { "--user", "alice:s3cret" };
    if (isPlaintextServer)
    {
        serverArguments.Add("--allow-plaintext-auth");
    }

    if (hasCertificate)
    {
        serverArguments.AddRange(["--cert", certificateFile, "--key", Path.Combine(workingFolder, "server.key")]);
    }

    return serverArguments;
}

void PrintStartRefusal(CallToolResult refusal)
{
    JsonElement detail = refusal.StructuredContent!.Value;
    string toolErrorWord = refusal.IsError == true ? "yes" : "no";
    Console.WriteLine($"tool error: {toolErrorWord}, exit_code {detail.GetProperty("exit_code")} ({detail.GetProperty("exit_code_name")})");
    Console.WriteLine(refusal.Content.OfType<TextContentBlock>().Single().Text);
}

async Task RunCaseAsync()
{
    switch (caseName)
    {
        case "offered":
        case "plain-offered":
            CurlAnswer featuresAnswer = await SendByHandAsync("open.xml");
            Console.WriteLine(Between(featuresAnswer.StandardOutput, "<stream:features>", "</stream:features>"));
            break;
        case "early":
        case "plain-login":
            CurlAnswer loginAnswer = await SendByHandAsync("login.xml");
            Console.WriteLine(Regex.Match(loginAnswer.StandardOutput, "<failure.*</failure>|<success[^>]*>").Value);
            break;
        case "xmpps":
            await AskDiscoveryInfoAsync(xmppsUrl, "alice:s3cret", "--cacert", certificateFile);
            break;
        case "untrusted":
            await AskDiscoveryInfoAsync(xmppUrl, "alice:s3cret");
            break;
        case "wrong":
            await AskDiscoveryInfoAsync(xmppUrl, "alice:wrong", "--cacert", certificateFile);
            break;
        case "no-login":
            await AskDiscoveryInfoAsync(xmppUrl, null, "--cacert", certificateFile);
            break;
        case "plain-curl":
            await AskDiscoveryInfoAsync(xmppUrl, "alice:s3cret");
            break;
        case "plain-wrong":
            await AskDiscoveryInfoAsync(xmppUrl, "alice:wrong");
            break;
        case "recorded":
            await RunCurlAsync("--cacert", certificateFile, "-u", "alice:s3cret", xmppUrl + "127.0.0.1");
            await PrintWhatTheServerRecordedAsync();
            break;
        case "recorded-early":
            await SendByHandAsync("login.xml");
            await PrintWhatTheServerRecordedAsync();
            break;
        default:
            await AskDiscoveryInfoAsync(xmppUrl, "alice:s3cret", "--cacert", certificateFile);
            break;
    }
}

static string Between(string text, string from, string to)
{
    int start = text.IndexOf(from, StringComparison.Ordinal);
    int end = text.IndexOf(to, StringComparison.Ordinal) + to.Length;
    return text[start..end];
}

// The curl tool runs curl's own arguments: -s keeps the progress meter out, -S puts an error message back, and -u is the login.
async Task<CurlAnswer> RunCurlAsync(params string[] curlArguments)
{
    string[] allArguments = ["-s", "-S", .. curlArguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = allArguments });
    JsonElement answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text).RootElement;
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    string standardOutput = answer.GetProperty("standardOutput").GetProperty("content").GetString() ?? "";
    string standardError = answer.GetProperty("standardError").GetProperty("content").GetString()?.TrimEnd() ?? "";
    return new CurlAnswer(exitCode, standardOutput, standardError);
}

// curl upgrades with STARTTLS itself when the server asks, logs in, and asks the server's domain what it is.
async Task AskDiscoveryInfoAsync(string serverUrl, string? login, params string[] extraCurlArguments)
{
    var curlArguments = new List<string>(extraCurlArguments);
    if (login is not null)
    {
        curlArguments.AddRange(["-u", login]);
    }

    curlArguments.Add(serverUrl + "127.0.0.1");
    CurlAnswer answer = await RunCurlAsync(curlArguments.ToArray());
    Console.Write(DiscoveryOutcome(answer));
}

// A refusal is an exit code and a message, not a tool error; a TLS error's wording is the TLS library's, so only its code is shown.
string DiscoveryOutcome(CurlAnswer answer)
{
    return answer.ExitCode switch
    {
        0 => answer.StandardOutput,
        60 => $"refused: exit {answer.ExitCode}\n",
        _ => $"refused: exit {answer.ExitCode}, {answer.StandardError}\n",
    };
}

// A raw client, by hand: telnet:// does nothing to the bytes, and -T uploads a file as they are. A telnet connection
// stays open, so -m 3 ends the wait for more, with exit 28, and what the server had sent by then is the answer.
async Task<CurlAnswer> SendByHandAsync(string stanzaFile)
{
    string telnetUrl = "telnet://" + new Uri(xmppUrl).Authority;
    return await RunCurlAsync("-m", "3", "-T", Path.Combine(workingFolder, stanzaFile), telnetUrl);
}

// What the server recorded of its first exchange, as get_exchanges answers it: every chunk of it in order, decrypted,
// so what came before the upgrade and what came after are both in the record. The exchange ends a moment after the
// client has gone, so the agent waits for that event, with a bound, before it reads.
async Task PrintWhatTheServerRecordedAsync()
{
    await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_ended" },
        ["timeout_ms"] = 10000,
    });
    CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    JsonElement firstExchange = result.StructuredContent!.Value.GetProperty("exchanges")[0];
    foreach (JsonElement chunk in firstExchange.GetProperty("chunks").EnumerateArray())
    {
        string? step = DescribeStep(chunk);
        if (step is not null)
        {
            Console.WriteLine(step);
        }
    }
}

// One chunk of the record, as a step of the login; null for a chunk that is no step of it.
string? DescribeStep(JsonElement chunk)
{
    string data = chunk.GetProperty("data").GetString()!;
    bool isFromClient = chunk.GetProperty("direction").GetString() != "sent";
    return data switch
    {
        _ when data.Contains("<required/>") => "server offers STARTTLS, required",
        _ when isFromClient && data.Contains("<starttls") => "client asks for STARTTLS",
        _ when data.Contains("<proceed") => "server proceeds",
        _ when data.Contains("<mechanisms") => "server offers mechanisms",
        _ when isFromClient && data.Contains("<auth") => "client sends its login",
        _ when data.Contains("<encryption-required/>") => "server refuses it: encryption-required",
        _ when data.Contains("<success") => "server accepts it",
        _ => null,
    };
}

// What the curl tool answers: curl's exit code and what it wrote to each stream.
record CurlAnswer(int ExitCode, string StandardOutput, string StandardError);
