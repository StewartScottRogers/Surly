// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent asks an XMPP server what it offers: surl-mcp starts the server and reports what it saw,
// curl-mcp asks with service discovery. Run: dotnet run discover.cs -- <case>
//   solution        the server's own disco info
//   account         the disco info of an account
//   items-not-asked ?disco;items, and the question curl really sent
//   stanza-errors   an unknown node, an account with no stream, a foreign domain
//   login           no login, and a wrong password
//   untrusted       no --cacert
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string caseName = args.Length > 0 ? args[0] : "solution";
string[] trustTheCertificate = ["--cacert", "server.pem"];
string[] trustAndLogInAsAlice = [.. trustTheCertificate, "-u", "alice:s3cret"];

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. server.pem and
// server.key, made by `openssl` in setup, are in it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// An XMPP server with a certificate and two accounts: TLS is required before a login.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "xmpp://127.0.0.1:0" },
    ["arguments"] = new[] { "--cert", "server.pem", "--key", "server.key", "--user", "alice:s3cret", "--user", "bob:hunter2" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

switch (caseName)
{
    case "solution":
        await AskAsync([.. trustAndLogInAsAlice, serverUrl + "127.0.0.1"]);
        break;
    case "account":
        await AskAsync([.. trustAndLogInAsAlice, serverUrl + "alice@127.0.0.1"]);
        break;
    case "items-not-asked":
        await AskAsync([.. trustAndLogInAsAlice, serverUrl + "127.0.0.1?disco;items"]);
        await PrintQuestionsCurlAskedAsync();
        break;
    case "stanza-errors":
        await AskAsync([.. trustAndLogInAsAlice, serverUrl + "127.0.0.1?disco;node=x"]);
        await AskAsync([.. trustAndLogInAsAlice, serverUrl + "bob@127.0.0.1"]);
        await AskAsync([.. trustAndLogInAsAlice, serverUrl + "example.com"]);
        break;
    case "login":
        await AskAsync([.. trustTheCertificate, serverUrl + "127.0.0.1"]);
        await AskAsync([.. trustTheCertificate, "-u", "alice:wrong", serverUrl + "127.0.0.1"]);
        break;
    case "untrusted":
        await AskAsync(["-u", "alice:s3cret", serverUrl + "127.0.0.1"]);
        break;
    default:
        Console.Error.WriteLine($"unknown case {caseName}");
        return 2;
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

// The curl tool runs curl's own arguments. With no -d, an xmpp: URL asks service discovery, so
// curl writes the answer.
async Task AskAsync(string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = curlArguments.Prepend("-sS").ToArray(),
    });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    JsonElement root = answer.RootElement;
    int exitCode = root.GetProperty("exitCode").GetInt32();
    string standardOutput = root.GetProperty("standardOutput").GetProperty("content").GetString()!.Trim();
    string standardError = root.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
    string whatCurlSaid = WhatCurlSaid(exitCode, standardOutput, standardError);
    string toolErrorWord = result.IsError == true ? "yes" : "no";
    Console.WriteLine($"curl exit {exitCode}, tool error {toolErrorWord}: {whatCurlSaid}");
}

// The text of a certificate failure is the TLS library's and differs by platform, so it is reduced
// to curl's exit code.
string WhatCurlSaid(int exitCode, string standardOutput, string standardError)
{
    return exitCode switch
    {
        60 => "certificate not trusted",
        0 => standardOutput,
        _ => standardError,
    };
}

// get_exchanges answers what each client sent and what the server sent back, as text. The program
// prints the IQ questions curl asked, from the chunks the server received.
async Task PrintQuestionsCurlAskedAsync()
{
    // The server records the last bytes of an exchange a moment after curl has its answer: ask again
    // until a question is there, for at most 10 s.
    List<string> questions = await DiscoveryQuestionsReceivedAsync();
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (questions.Count == 0 && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
        questions = await DiscoveryQuestionsReceivedAsync();
    }

    foreach (string question in questions)
    {
        Console.WriteLine($"curl asked: {question}");
    }
}

async Task<List<string>> DiscoveryQuestionsReceivedAsync()
{
    CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    return result.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .SelectMany(exchange => exchange.GetProperty("chunks").EnumerateArray())
        .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
        .Select(chunk => chunk.GetProperty("data").GetString()!)
        .Where(data => data.Contains("disco#"))
        .ToList();
}
