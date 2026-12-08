// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tests that a pinned SFTP host key survives restarts (surl-mcp start_server and stop_server)
// and that a changed key is refused (curl-mcp's curl tool with --hostpubsha256).
// Run: dotnet run program.cs -- <scenario>
//   kept       three starts with host_key; fetch with the pin after each
//   rekeyed    one start with other_key; fetch with host_key's pin
//   throwaway  two starts with --throwaway-hostkey; compare the keys served
//   nokey      a start with no host key at all
#:package ModelContextProtocol.Core@2.4.0

using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args[0];

// Both hosts are confined to this folder, which holds the keys ssh-keygen made.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

string pin = PinFromPublicKeyFile("host_key.pub");

return scenario switch
{
    "kept" => await RestartWithKeptKeyAsync(),
    "rekeyed" => await StartWithChangedKeyAsync(),
    "throwaway" => await RestartWithThrowawayKeysAsync(),
    _ => await StartWithNoHostKeyAsync(),
};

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

// The pin, made once from host_key.pub before any server runs, as ssh-keygen -l prints it.
string PinFromPublicKeyFile(string publicKeyFile)
{
    string encodedKeyBlob = File.ReadAllText(publicKeyFile).Split(' ')[1];
    byte[] keyBlob = Convert.FromBase64String(encodedKeyBlob);
    byte[] fingerprint = SHA256.HashData(keyBlob);
    return Convert.ToBase64String(fingerprint).TrimEnd('=');
}

async Task<int> RestartWithKeptKeyAsync()
{
    var servedFingerprints = new List<string>();
    for (int start = 1; start <= 3; start++)
    {
        JsonElement server = await StartServerAsync("--hostkey", "host_key");
        string fetched = await FetchWithPinAsync(server);
        Console.WriteLine($"start {start}: {fetched}");
        servedFingerprints.Add(ServedFingerprint(server));
        await StopServerAsync(server);
    }

    bool wasOneKeyServed = servedFingerprints.Distinct().Count() == 1;
    Console.WriteLine(wasOneKeyServed ? "one key served" : "keys differ");
    return 0;
}

// What the server judged: the connection ended, and no login was ever judged on it.
async Task<int> StartWithChangedKeyAsync()
{
    JsonElement server = await StartServerAsync("--hostkey", "other_key");
    Console.WriteLine(await FetchWithPinAsync(server));
    string serverId = server.GetProperty("server_id").GetString()!;
    await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_ended" },
        ["timeout_ms"] = 5000,
    });
    CallToolResult logins = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
    });
    int loginsJudged = logins.StructuredContent!.Value.GetProperty("events").GetArrayLength();
    Console.WriteLine($"login_judged events: {loginsJudged}");
    return 1;
}

async Task<int> RestartWithThrowawayKeysAsync()
{
    JsonElement firstServer = await StartServerAsync("--throwaway-hostkey");
    await StopServerAsync(firstServer);
    JsonElement secondServer = await StartServerAsync("--throwaway-hostkey");
    Console.WriteLine(firstServer.GetProperty("log_lines")[0].GetString());
    bool isSameKey = ServedFingerprint(firstServer) == ServedFingerprint(secondServer);
    Console.WriteLine(isSameKey ? "same key" : "a different key after the restart");
    return 0;
}

async Task<int> StartWithNoHostKeyAsync()
{
    JsonElement refusal = await StartServerAsync();
    JsonElement exitCode = refusal.GetProperty("exit_code");
    Console.WriteLine($"exit_code: {exitCode} ({refusal.GetProperty("exit_code_name")})");
    Console.WriteLine(refusal.GetProperty("lines")[0].GetString());
    return exitCode.GetInt32();
}

// One start: the key option, -v so the log names the key served, one account and one file.
async Task<JsonElement> StartServerAsync(params string[] keyOption)
{
    string[] serverArguments = [.. keyOption, "-v", "--user", "alice:s3cret"];
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "sftp://127.0.0.1:0" },
        ["arguments"] = serverArguments,
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });
    return started.StructuredContent!.Value;
}

async Task StopServerAsync(JsonElement server)
{
    string? serverId = server.GetProperty("server_id").GetString();
    await surl.CallToolAsync("stop_server", new Dictionary<string, object?> { ["server_id"] = serverId });
}

// The fingerprint a start's log_lines say it served.
string ServedFingerprint(JsonElement server)
{
    Match servedKeyLine = server
        .GetProperty("log_lines")
        .EnumerateArray()
        .Select(line => Regex.Match(line.GetString()!, @"--hostpubsha256 (\S+?)[ )]"))
        .First(match => match.Success);
    return servedKeyLine.Groups[1].Value;
}

// A fetch with the pin through curl-mcp's curl tool: the file, or the exit code and first error line.
async Task<string> FetchWithPinAsync(JsonElement server)
{
    string url = server.GetProperty("bound_urls")[0].GetString()!;
    CallToolResult fetched = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-sS", "--hostpubsha256", pin, "-u", "alice:s3cret", url + "hello.txt" },
    });
    JsonElement answer = JsonDocument.Parse(fetched.Content.OfType<TextContentBlock>().Single().Text).RootElement;
    JsonElement exitCode = answer.GetProperty("exitCode");
    if (exitCode.GetInt32() != 0)
    {
        string standardError = answer.GetProperty("standardError").GetProperty("content").GetString()!;
        string firstErrorLine = standardError.Split('\n')[0].TrimEnd('\r');
        return $"exitCode {exitCode}: {firstErrorLine}";
    }

    string standardOutput = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    return standardOutput.TrimEnd();
}
