// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent logs in to a surl-mcp server through curl-mcp with a user name and password kept in
// Windows Credential Manager: it names the credential, never the password.
// Run: dotnet run log-in-from-the-store.cs [-- solution|no-login|wrong|u-before|u-after|unsaved|basic|extensions-off]
//   solution        alice's saved credential, with Digest (the default)
//   no-login        no login at all
//   wrong           a credential saved with the wrong password
//   u-before        -u bob:wrong before --user-from-keychain
//   u-after         -u bob:wrong after --user-from-keychain
//   unsaved         a name with nothing saved under it
//   basic           the saved credential without --digest
//   extensions-off  curl-mcp started with CURL_EXTENSIONS=0
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string SavedUser = "alice";
const string SavedPassword = "s3cret";

string scenario = args.Length > 0 ? args[0] : "solution";
bool areExtensionsOff = scenario == "extensions-off";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", areExtensionsOff);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", areExtensionsOff);

// One account and one file, in memory, on a free port.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["arguments"] = new[] { "--user", $"{SavedUser}:{SavedPassword}" },
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
string baseUrl = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
string fileUrl = baseUrl + "hello.txt";

// The credential's name carries the port, so runs side by side do not share one.
int port = new Uri(baseUrl).Port;
string credentialName = $"surly-{port}";

switch (scenario)
{
    case "solution":
        await WithSavedCredentialAsync(SavedPassword, async () =>
        {
            JsonElement answer = await CurlAsync("-sS", "--digest", "--user-from-keychain", credentialName, "-w", "%{http_code}", fileUrl);
            Console.WriteLine(StandardOutput(answer));
            bool isPasswordInAnswer = answer.GetRawText().Contains(SavedPassword);
            Console.WriteLine($"password in the answer: {(isPasswordInAnswer ? "yes" : "no")}");
        });
        break;
    case "no-login":
        Console.WriteLine(StandardOutput(await CurlAsync("-s", "-o", "hello.out", "-w", "%{http_code}", fileUrl)));
        break;
    case "wrong":
        await WithSavedCredentialAsync("wrong", async () =>
            Console.WriteLine(StandardOutput(await CurlAsync("-s", "--digest", "--user-from-keychain", credentialName, "-o", "hello.out", "-w", "%{http_code}", fileUrl))));
        break;
    case "u-before":
        await WithSavedCredentialAsync(SavedPassword, async () =>
            Console.Write(StandardOutput(await CurlAsync("-sS", "--digest", "-u", "bob:wrong", "--user-from-keychain", credentialName, fileUrl))));
        break;
    case "u-after":
        await WithSavedCredentialAsync(SavedPassword, async () =>
            Console.Write(StandardOutput(await CurlAsync("-sS", "--digest", "--user-from-keychain", credentialName, "-u", "bob:wrong", fileUrl))));
        break;
    case "unsaved":
        await ShowUnsavedNameAsync();
        break;
    case "basic":
        await WithSavedCredentialAsync(SavedPassword, async () =>
            Console.WriteLine(StandardOutput(await CurlAsync("-s", "--user-from-keychain", credentialName, "-o", "hello.out", "-w", "%{http_code}", fileUrl))));
        break;
    case "extensions-off":
        await ShowRefusalAsync();
        break;
}

return 0;

async Task<McpClient> StartHostAsync(string command, string rootVariable, bool shouldTurnExtensionsOff)
{
    var environment = new Dictionary<string, string?> { [rootVariable] = workingFolder };
    if (shouldTurnExtensionsOff)
    {
        environment["CURL_EXTENSIONS"] = "0";
    }

    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = environment,
    });
    return await McpClient.CreateAsync(transport);
}

// The test's side, not the agent's: cmdkey saves alice under the credential's name in Windows
// Credential Manager, the agent's step runs, and cmdkey deletes the credential again.
async Task WithSavedCredentialAsync(string password, Func<Task> agentStep)
{
    RunCmdkey($"/generic:{credentialName}", $"/user:{SavedUser}", $"/pass:{password}");
    try
    {
        await agentStep();
    }
    finally
    {
        RunCmdkey($"/delete:{credentialName}");
    }
}

void RunCmdkey(params string[] cmdkeyArguments)
{
    var startInfo = new ProcessStartInfo("cmdkey") { RedirectStandardOutput = true };
    foreach (string argument in cmdkeyArguments)
    {
        startInfo.ArgumentList.Add(argument);
    }

    using Process cmdkey = Process.Start(startInfo)!;
    cmdkey.StandardOutput.ReadToEnd();
    cmdkey.WaitForExit();
    if (cmdkey.ExitCode != 0)
    {
        throw new InvalidOperationException($"cmdkey exited {cmdkey.ExitCode}");
    }
}

// A name with no credential: curl fails before it connects, so port 1, where nothing listens, still gets 67.
async Task ShowUnsavedNameAsync()
{
    CallToolResult result = await CallCurlToolAsync("-sS", "--digest", "--user-from-keychain", $"surly-unsaved-{port}", "http://127.0.0.1:1/hello.txt");
    JsonElement answer = ParseAnswer(result);
    Console.WriteLine($"tool error: {(result.IsError == true ? "yes" : "no")}");
    Console.WriteLine($"exit code: {answer.GetProperty("exitCode").GetInt32()}");
    Console.Write(answer.GetProperty("standardError").GetProperty("content").GetString()!.Replace("\r\n", "\n"));
}

// With CURL_EXTENSIONS=0, curl-mcp refuses the option before it runs curl.
async Task ShowRefusalAsync()
{
    CallToolResult result = await CallCurlToolAsync("-sS", "--user-from-keychain", credentialName, fileUrl);
    JsonElement failure = ParseAnswer(result).GetProperty("failure");
    Console.WriteLine($"tool error: {(result.IsError == true ? "yes" : "no")}");
    Console.WriteLine($"{failure.GetProperty("kind").GetString()}: {failure.GetProperty("text").GetString()}");
}

// curl-mcp's curl tool runs curl with these arguments and answers in text, as JSON.
async Task<JsonElement> CurlAsync(params string[] curlArguments)
{
    return ParseAnswer(await CallCurlToolAsync(curlArguments));
}

async Task<CallToolResult> CallCurlToolAsync(params string[] curlArguments)
{
    return await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
}

JsonElement ParseAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    return answer.RootElement.Clone();
}

string StandardOutput(JsonElement answer)
{
    return answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
}
