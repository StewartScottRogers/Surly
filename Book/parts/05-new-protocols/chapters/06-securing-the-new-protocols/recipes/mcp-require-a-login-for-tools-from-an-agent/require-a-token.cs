// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts an MCP server over TLS that lists its tools only to a client with its token
// (surl-mcp), and asks for them with and without the token (curl-mcp), over the official MCP SDK.
// Run: dotnet run require-a-token.cs -- <case>
//   token       mcps, the certificate trusted, the token sent (the default)
//   call        the same, calling read_file
//   transfer    the token as an Authorization header through the transfer tool
//   none        no token          wrong       another token
//   password    a user name and password instead of a token
//   untrusted   the token, but the certificate not trusted
//   plain       the token over plain mcp
//   plaintext   the same, with --allow-plaintext-auth
//   anonymous   mcps with --allow-anonymous, no token
//   no-cert     mcps with no certificate
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "token";
bool isPlainMcp = scenario is "plain" or "plaintext";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl-mcp: one token (an account with an empty user name) and one password account.
bool servesCertificate = !isPlainMcp && scenario != "no-cert";

var serverArguments = new List<string> { "--user", ":agent-token-1", "--user", "alice:secret" };
if (servesCertificate)
{
    serverArguments.AddRange(["--cert", "server.pem", "--key", "server.key"]);
}

if (scenario == "plaintext")
{
    serverArguments.Add("--allow-plaintext-auth");
}

if (scenario == "anonymous")
{
    serverArguments.Add("--allow-anonymous");
}

string listenUrl = isPlainMcp ? "mcp://127.0.0.1:0" : "mcps://127.0.0.1:0";
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { listenUrl },
    ["arguments"] = serverArguments,
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
if (started.IsError == true)
{
    Console.WriteLine($"exit_code: {startedServer.GetProperty("exit_code")} ({startedServer.GetProperty("exit_code_name")})");
    Console.WriteLine(TextOf(started));
    return 1;
}

string toolsUrl = startedServer.GetProperty("bound_urls")[0].GetString()! + "mcp";
CallToolResult result = scenario == "transfer"
    ? await AskWithTransferToolAsync(toolsUrl)
    : await AskWithCurlToolAsync(toolsUrl);

bool isToolError = result.IsError == true;
string toolErrorShown = isToolError ? "yes" : "no";
Console.WriteLine($"tool error: {toolErrorShown}");
return isToolError ? 1 : 0;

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

// transfer: the request as fields; the token goes in an Authorization header.
async Task<CallToolResult> AskWithTransferToolAsync(string url)
{
    JsonElement authorizationHeader = JsonDocument.Parse("""[{"name":"Authorization","value":"Bearer agent-token-1"}]""").RootElement;
    CallToolResult transferResult = await curl.CallToolAsync("transfer", new Dictionary<string, object?>
    {
        ["url"] = url,
        ["caFile"] = "server.pem",
        ["headers"] = authorizationHeader,
    });
    JsonElement answer = JsonDocument.Parse(TextOf(transferResult)).RootElement;
    JsonElement failure = answer.GetProperty("failure");
    bool hasFailed = failure.ValueKind is not JsonValueKind.Null;
    if (hasFailed)
    {
        Console.Write($"failure: {failure.GetProperty("kind")}: {failure.GetProperty("text")}\n");
        return transferResult;
    }

    Console.Write(answer.GetProperty("body").GetProperty("content").GetString());
    return transferResult;
}

// curl: curl's own command line, as a list of arguments.
async Task<CallToolResult> AskWithCurlToolAsync(string url)
{
    var curlArguments = new List<string> { "-sS" };
    bool trustsCertificate = scenario != "untrusted" && !isPlainMcp;
    if (trustsCertificate)
    {
        curlArguments.AddRange(["--cacert", "server.pem"]);
    }

    curlArguments.AddRange(LoginArguments(scenario));
    if (scenario == "call")
    {
        curlArguments.AddRange(["-d", """{"name":"read_file","arguments":{"path":"hello.txt"}}"""]);
    }

    curlArguments.Add(url);
    CallToolResult curlResult = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    JsonElement answer = JsonDocument.Parse(TextOf(curlResult)).RootElement;
    Console.WriteLine($"exitCode: {answer.GetProperty("exitCode")}");
    Console.Write(answer.GetProperty("standardOutput").GetProperty("content").GetString());
    Console.Write(answer.GetProperty("standardError").GetProperty("content").GetString());
    return curlResult;
}

static string[] LoginArguments(string scenario) => scenario switch
{
    "none" or "anonymous" => [],
    "wrong" => ["--oauth2-bearer", "agent-token-2"],
    "password" => ["-u", "alice:secret"],
    _ => ["--oauth2-bearer", "agent-token-1"],
};

static string TextOf(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;
