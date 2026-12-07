// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent's side of the conversation, as a C# file-based app: `dotnet run program.cs -- trusted`
// (also: untrusted, wrong-password, no-certificate, self-signed, self-signed-skip). It starts surl-mcp
// and curl-mcp over standard input and output with the official MCP SDK and calls their tools.
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string mode = args[0];

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it, and server.pem and server.key are in it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

List<string> serverOptions = ChooseServerOptions(mode);
CallToolResult started = await StartSmbsServerAsync(surl, serverOptions);
bool wasStartRefused = started.IsError == true;
if (wasStartRefused)
{
    PrintStartRefusal(started);
    return 0;
}

string readmeUrl = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()! + "docs/readme.txt";
List<string> curlArguments = ChooseCurlArguments(mode, readmeUrl);
CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
JsonElement answer = ReadJsonAnswer(result);
string text = ReadStreamText(answer, "standardOutput") ?? ReadStreamText(answer, "standardError") ?? "";
int exitCode = answer.GetProperty("exitCode").GetInt32();
Console.WriteLine($"read: exit {exitCode} {text.Trim()}".TrimEnd());
return 0;

static async Task<McpClient> StartHostAsync(string command, string rootVariable, string rootFolder)
{
    var transportOptions = new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = rootFolder },
    };
    return await McpClient.CreateAsync(new StdioClientTransport(transportOptions));
}

// surl-mcp: start_server has no TLS fields, so the certificate goes in as surl's own words.
static List<string> ChooseServerOptions(string mode)
{
    var serverOptions = new List<string> { "-u", "alice:s3cret", "--auth", "ntlmv1" };
    bool isSelfSigned = mode.StartsWith("self-signed");
    bool hasCertificateFiles = !isSelfSigned && mode != "no-certificate";
    if (isSelfSigned)
    {
        serverOptions.Add("--self-signed");
        return serverOptions;
    }

    if (hasCertificateFiles)
    {
        serverOptions.AddRange(["--cert", "server.pem", "--key", "server.key"]);
    }

    return serverOptions;
}

static async Task<CallToolResult> StartSmbsServerAsync(McpClient surl, List<string> serverOptions)
{
    return await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "smbs://127.0.0.1:0" },
        ["arguments"] = serverOptions,
        ["files"] = new Dictionary<string, string> { ["docs/readme.txt"] = "read me first\n" },
    });
}

// A refusal is a tool error: surl's line as text, and its exit code in the structured content.
static void PrintStartRefusal(CallToolResult started)
{
    JsonElement refusal = started.StructuredContent!.Value;
    int exitCode = refusal.GetProperty("exit_code").GetInt32();
    string? exitCodeName = refusal.GetProperty("exit_code_name").GetString();
    Console.WriteLine($"start: refused, exit {exitCode} {exitCodeName}");
    Console.WriteLine(started.Content.OfType<TextContentBlock>().First().Text.Trim());
}

// curl-mcp: the curl tool takes curl's own arguments, so --cacert and -k are there; transfer has only insecure.
static List<string> ChooseCurlArguments(string mode, string readmeUrl)
{
    bool isWrongPassword = mode == "wrong-password";
    bool shouldTrustServerCertificate = mode is "trusted" or "wrong-password";
    bool shouldSkipCertificateCheck = mode == "self-signed-skip";

    string login = isWrongPassword ? "alice:guess" : "alice:s3cret";
    var curlArguments = new List<string> { "-s", "-S", "-u", login };
    if (shouldTrustServerCertificate)
    {
        curlArguments.AddRange(["--cacert", "server.pem"]);
    }

    if (shouldSkipCertificateCheck)
    {
        curlArguments.Add("-k");
    }

    curlArguments.Add(readmeUrl);
    return curlArguments;
}

// A stream's text, or null when curl wrote nothing to it.
static string? ReadStreamText(JsonElement answer, string streamName)
{
    JsonElement stream = answer.GetProperty(streamName);
    if (stream.ValueKind is not JsonValueKind.Object)
    {
        return null;
    }

    string? text = stream.GetProperty("content").GetString();
    return string.IsNullOrEmpty(text) ? null : text;
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
