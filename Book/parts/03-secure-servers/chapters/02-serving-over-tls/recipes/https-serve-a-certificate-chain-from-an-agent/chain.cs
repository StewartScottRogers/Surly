// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts a surl-mcp HTTPS server from a certificate chain file and fetches from it
// through curl-mcp, trusting only the root. The certificates come from setup: in recipe.yml.
// Run: dotnet run chain.cs [-- fetch|leaf-only|no-trust|root-in-the-file|leaf-first|key-match]
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "fetch";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it, and the
// certificate files lie in it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

(string certificateFile, string keyFile) = CertificateAndKeyFor(scenario);
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "https://127.0.0.1:0" },
    ["arguments"] = new[] { "--cert", certificateFile, "--key", keyFile },
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});

if (started.IsError == true)
{
    ReportRefusedStart(started);
    return 0;
}

string helloUrl = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()! + "hello.txt";

bool shouldTrustRoot = scenario != "no-trust";
CallToolResult fetched = await curl.CallToolAsync("curl", new Dictionary<string, object?>
{
    ["args"] = CurlArgumentsFor(shouldTrustRoot, helloUrl),
});
using JsonDocument answer = JsonDocument.Parse(TextOf(fetched));
Console.WriteLine($"exit code: {answer.RootElement.GetProperty("exitCode").GetInt32()}");
Console.Write(answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString());
string toolErrorAnswer = fetched.IsError == true ? "yes" : "no";
Console.WriteLine($"tool error: {toolErrorAnswer}");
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

// Which certificate file the server sends, and the key for the leaf at its head.
static (string CertificateFile, string KeyFile) CertificateAndKeyFor(string scenario)
{
    return scenario switch
    {
        "leaf-only" => ("leaf2.pem", "leaf2.key"),
        "root-in-the-file" => ("full.pem", "leaf.key"),
        "leaf-first" => ("reversed.pem", "leaf.key"),
        "key-match" => ("chain.pem", "inter.key"),
        _ => ("chain.pem", "leaf.key"),
    };
}

// A certificate file the server cannot use stops the start: surl's exit code 58, in structured content.
static void ReportRefusedStart(CallToolResult started)
{
    JsonElement refusal = started.StructuredContent!.Value;
    string exitCodeName = refusal.GetProperty("exit_code_name").GetString()!;
    Console.WriteLine($"start refused: {refusal.GetProperty("exit_code")} ({exitCodeName})");

    bool isCertificateLoadFailure = TextOf(started).StartsWith("surl: (58) Could not load the server certificate: ");
    Console.WriteLine(isCertificateLoadFailure);
}

// The client trusts the root alone, or nothing. --ssl-no-revoke: the test certificates carry no
// revocation address, which Windows' Schannel would otherwise insist on.
static List<string> CurlArgumentsFor(bool shouldTrustRoot, string url)
{
    var arguments = new List<string> { "-s", "--ssl-no-revoke" };
    if (shouldTrustRoot)
    {
        arguments.AddRange(["--cacert", "root.pem"]);
    }

    arguments.Add(url);
    return arguments;
}

static string TextOf(CallToolResult result) =>
    result.Content.OfType<TextContentBlock>().Single().Text;
