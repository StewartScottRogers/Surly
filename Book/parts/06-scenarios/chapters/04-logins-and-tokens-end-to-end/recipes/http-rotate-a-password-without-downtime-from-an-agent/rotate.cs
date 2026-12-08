// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent rotates a shared password on a surl-mcp server that serves HTTPS and FTP: it adds the
// new account beside the old, moves each client, reads which logins still name the old account,
// and removes it last.
// Run: dotnet run rotate.cs [-- rotate|in-place|last|unknown]
//   rotate    the whole rotation (the default)
//   in-place  add_account for a name that exists
//   last      remove_account of the only account, then a GET with no login
//   unknown   remove_account of a name the server does not hold
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string mode = args.Length > 0 ? args[0] : "rotate";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// One server, HTTPS and FTP, the certificate from this folder, one account.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "https://127.0.0.1:0", "ftp://127.0.0.1:0" },
    ["arguments"] = new[] { "--cert", "server.pem", "--key", "server.key", "--user", "app-v1:old-secret" },
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
JsonElement boundUrls = startedServer.GetProperty("bound_urls");
string serverId = startedServer.GetProperty("server_id").GetString()!;
string webFileUrl = boundUrls[0].GetString()! + "hello.txt";
string ftpFileUrl = boundUrls[1].GetString()! + "hello.txt";

switch (mode)
{
    case "in-place":
        await ReplaceAPasswordInPlaceAsync();
        return 0;
    case "last":
        await RemoveTheOnlyAccountAsync();
        return 0;
    case "unknown":
        Console.WriteLine($"remove_account app-v0: {await CallAccountToolAsync("remove_account", "app-v0")}");
        return 0;
}

// 1. The new password goes on a second account, beside the old one.
Console.WriteLine($"add_account app-v2: {await CallAccountToolAsync("add_account", "app-v2", "new-secret")}");

// 2. The web client moves; the FTP job has not yet. Both log in.
Console.WriteLine($"https app-v2: {await FetchOverHttpsAsync("app-v2:new-secret")}");
Console.WriteLine($"ftp app-v1: {await FetchOverFtpAsync("app-v1:old-secret")}");

// 3. Who still uses the old password: the logins the server judged for app-v1.
await PrintLoginsStillOnTheOldAccountAsync();

// 4. The FTP job moves; then the old account goes.
Console.WriteLine($"ftp app-v2: {await FetchOverFtpAsync("app-v2:new-secret")}");
Console.WriteLine($"remove_account app-v1: {await CallAccountToolAsync("remove_account", "app-v1")}");

// 5. The old password is refused everywhere; the new one is not.
Console.WriteLine($"https app-v1: {await FetchOverHttpsAsync("app-v1:old-secret")}");
Console.WriteLine($"ftp app-v1: {await FetchOverFtpAsync("app-v1:old-secret")}");
Console.WriteLine($"https app-v2: {await FetchOverHttpsAsync("app-v2:new-secret")}");
Console.WriteLine($"ftp app-v2: {await FetchOverFtpAsync("app-v2:new-secret")}");
return 0;

// Adding a name that exists replaces its password at once.
async Task ReplaceAPasswordInPlaceAsync()
{
    Console.WriteLine($"add_account app-v1 again: {await CallAccountToolAsync("add_account", "app-v1", "new-secret")}");
    Console.WriteLine($"https app-v1 old password: {await FetchOverHttpsAsync("app-v1:old-secret")}");
    Console.WriteLine($"https app-v1 new password: {await FetchOverHttpsAsync("app-v1:new-secret")}");
}

// Removing the only account leaves no login to ask for.
async Task RemoveTheOnlyAccountAsync()
{
    Console.WriteLine($"remove_account app-v1: {await CallAccountToolAsync("remove_account", "app-v1")}");
    Console.WriteLine($"https, no login: {await FetchOverHttpsAsync(login: null)}");
}

async Task PrintLoginsStillOnTheOldAccountAsync()
{
    CallToolResult found = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
        ["account"] = "app-v1",
    });
    JsonElement loginEvents = found.StructuredContent!.Value.GetProperty("events");
    foreach (JsonElement login in loginEvents.EnumerateArray())
    {
        string verdict = login.GetProperty("is_accepted").GetBoolean() ? "accepted" : "refused";
        Console.WriteLine($"still on app-v1: {login.GetProperty("scheme")} {login.GetProperty("mechanism")} {verdict}");
    }
}

// surl-mcp's add_account or remove_account: the structured answer, or the tool error's text.
async Task<string> CallAccountToolAsync(string toolName, string user, string? password = null)
{
    var toolArguments = new Dictionary<string, object?> { ["server_id"] = serverId, ["user"] = user };
    if (password is not null)
    {
        toolArguments["password"] = password;
    }

    CallToolResult result = await surl.CallToolAsync(toolName, toolArguments);
    if (result.IsError == true)
    {
        return $"error: {result.Content.OfType<TextContentBlock>().First().Text}";
    }

    return result.StructuredContent!.Value.GetRawText();
}

// The web client: curl-mcp's curl tool, a GET over HTTPS (Basic with -u) trusting server.pem; the status code.
async Task<string> FetchOverHttpsAsync(string? login)
{
    string[] loginArguments = login is null ? [] : ["-u", login];
    JsonElement answer = await CurlAsync(["-s", "-o", "hello.out", "-w", "%{http_code}", "--cacert", "server.pem", .. loginArguments, webFileUrl]);
    return StandardOutput(answer);
}

// The FTP job: a download over explicit TLS (--ssl-reqd); the file, or curl's exit code.
async Task<string> FetchOverFtpAsync(string login)
{
    JsonElement answer = await CurlAsync(["-s", "--ssl-reqd", "--cacert", "server.pem", "-u", login, ftpFileUrl]);
    int curlExitCode = answer.GetProperty("exitCode").GetInt32();
    if (curlExitCode != 0)
    {
        return $"exit {curlExitCode}";
    }

    return StandardOutput(answer).TrimEnd();
}

string StandardOutput(JsonElement curlAnswer)
{
    return curlAnswer.GetProperty("standardOutput").GetProperty("content").GetString()!;
}

async Task<JsonElement> CurlAsync(string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    return answer.RootElement.Clone();
}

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
