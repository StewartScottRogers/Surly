// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent adds, replaces and removes the fixed Bearer token of a surl-mcp HTTPS server, the
// account whose user name is empty, and checks after each step which tokens it accepts.
// Run: dotnet run rotate-token.cs [-- rotate|refusals]
//   rotate    add, replace and remove the token (the default)
//   refusals  a second add_account, then set_account_password and remove_account with no token set
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string mode = args.Length > 0 ? args[0] : "rotate";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// An HTTPS server, the certificate from this folder, no account.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "https://127.0.0.1:0" },
    ["arguments"] = new[] { "--cert", "server.pem", "--key", "server.key" },
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string helloUrl = startedServer.GetProperty("bound_urls")[0].GetString()! + "hello.txt";

if (mode == "refusals")
{
    await PrintRefusalsAsync();
    return 0;
}

// 1. With no account the server needs no login. Adding the token closes it.
Console.WriteLine($"no token, no account: {await GetAsync(null)}");
Console.WriteLine($"add_account: {await ChangeTokenAccountAsync("add_account", "token-one")}");
Console.WriteLine($"no token: {await GetAsync(null)}");
Console.WriteLine($"token-one: {await GetAsync("token-one")}");

// 2. Replace it: the old token is refused from the next request on.
Console.WriteLine($"set_account_password: {await ChangeTokenAccountAsync("set_account_password", "token-two")}");
Console.WriteLine($"token-one: {await GetAsync("token-one")}");
Console.WriteLine($"token-two: {await GetAsync("token-two")}");

// 3. What the server judged: every token login is the account "bearer token", never the token.
await PrintJudgedLoginsAsync();

// 4. Remove it: the old token is refused, and the server, with no account left, still asks for a login.
Console.WriteLine($"remove_account: {await ChangeTokenAccountAsync("remove_account")}");
Console.WriteLine($"token-two: {await GetAsync("token-two")}");
Console.WriteLine($"no token: {await GetAsync(null)}");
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

async Task PrintRefusalsAsync()
{
    await ChangeTokenAccountAsync("add_account", "token-one");
    Console.WriteLine($"add_account again: {await ChangeTokenAccountAsync("add_account", "token-two")}");
    Console.WriteLine($"token-one: {await GetAsync("token-one")}");
    await ChangeTokenAccountAsync("remove_account");
    Console.WriteLine($"remove_account, none set: {await ChangeTokenAccountAsync("remove_account")}");
    Console.WriteLine($"set_account_password, none set: {await ChangeTokenAccountAsync("set_account_password", "token-two")}");
}

async Task PrintJudgedLoginsAsync()
{
    CallToolResult found = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
    });
    JsonElement judgedLogins = found.StructuredContent!.Value.GetProperty("events");
    foreach (JsonElement login in judgedLogins.EnumerateArray())
    {
        string verdict = login.GetProperty("is_accepted").GetBoolean() ? "accepted" : "refused";
        Console.WriteLine($"judged: {login.GetProperty("mechanism")} {login.GetProperty("account")} {verdict}");
    }
}

// add_account, set_account_password or remove_account for the empty user name, the Bearer-token
// account: the structured answer, or the tool error's text.
async Task<string> ChangeTokenAccountAsync(string tool, string? token = null)
{
    var arguments = new Dictionary<string, object?> { ["server_id"] = serverId, ["user"] = "" };
    if (token is not null)
    {
        arguments["password"] = token;
    }

    CallToolResult result = await surl.CallToolAsync(tool, arguments);
    bool isToolError = result.IsError == true;
    if (isToolError)
    {
        return $"error: {result.Content.OfType<TextContentBlock>().First().Text}";
    }

    return result.StructuredContent!.Value.GetRawText();
}

// curl-mcp's curl tool: a GET over HTTPS trusting server.pem, with the token as a Bearer header
// (--oauth2-bearer) or with none; the status code.
async Task<string> GetAsync(string? token)
{
    string[] bearerArguments = token is null ? [] : ["--oauth2-bearer", token];
    string[] curlArguments = ["-s", "-o", "hello.out", "-w", "%{http_code}", "--cacert", "server.pem", .. bearerArguments, helloUrl];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    return answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString()!;
}
