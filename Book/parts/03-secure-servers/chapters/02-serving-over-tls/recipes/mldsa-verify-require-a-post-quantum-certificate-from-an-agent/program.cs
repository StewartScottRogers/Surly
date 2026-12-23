// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent asks whether a server presents an ML-DSA certificate chain that verifies: surl-mcp
// starts an HTTPS server from a chain openssl made, and curl-mcp's curl tool fetches with
// --mldsa-verify. The certificates come from setup: in recipe.yml.
// Run: dotnet run program.cs -- <case>
//   mldsa               the ML-DSA chain, --mldsa-verify (the default)
//   classic             the RSA chain, --mldsa-verify
//   classic-plain       the RSA chain, no --mldsa-verify
//   classic-turned-off  the RSA chain, --mldsa-verify then --no-mldsa-verify
//   classic-insecure    the RSA chain, -k and --mldsa-verify
//   forged              the forged leaf, -k and --mldsa-verify
//   forged-insecure     the forged leaf, -k only
//   system-tls          the ML-DSA chain, neither --mldsa-verify nor --no-sessionid
//   check-only          the ML-DSA chain, --mldsa-verify, without --no-sessionid
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "mldsa";

// Both hosts are confined to this folder, which holds the chains and the leaf's key.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "https://127.0.0.1:0" },
    ["arguments"] = new[] { "--cert", ChainFileFor(scenario), "--key", "leaf.key" },
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
string helloUrl = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()! + "hello.txt";

List<string> curlArguments = CurlArgumentsFor(scenario, helloUrl);
CallToolResult fetched = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
JsonElement answer = JsonDocument.Parse(TextOf(fetched)).RootElement;
int exitCode = answer.GetProperty("exitCode").GetInt32();
if (exitCode == 0)
{
    Console.Write(ContentOf(answer, "standardOutput"));
    return 0;
}

// A refusal is a tool error; the agent reports curl's exit code and the first line of its message,
// which says why the chain was refused.
string toolErrorState = fetched.IsError == true ? "tool error" : "no error";
string reason = ContentOf(answer, "standardError").ReplaceLineEndings("\n").Split('\n')[0];
Console.WriteLine($"curl refused: {toolErrorState}, exitCode {exitCode}");
Console.WriteLine(reason);
return 1;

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

// pq.pem: the leaf an ML-DSA intermediate signed, then that intermediate. classic.pem: the same
// leaf signed by an RSA intermediate. forged.pem: the leaf signed by a forger in the ML-DSA
// intermediate's name, then the real intermediate. All three leaves share leaf.key.
static string ChainFileFor(string scenario)
{
    if (scenario.StartsWith("classic"))
    {
        return "classic.pem";
    }

    if (scenario.StartsWith("forged"))
    {
        return "forged.pem";
    }

    return "pq.pem";
}

// --no-sessionid sends the connection through Curl's own TLS client, which reads ML-DSA, where
// Windows' Schannel cannot. --ssl-no-revoke: the test certificates carry no revocation address,
// which Schannel's revocation check would otherwise insist on.
static List<string> CurlArgumentsFor(string scenario, string url)
{
    List<string> trustTheRoot = ["--no-sessionid", "--ssl-no-revoke", "--cacert", "root.pem"];
    List<string> trustNothing = ["--no-sessionid", "-k"];
    List<string> chosen = scenario switch
    {
        "classic-plain" => trustTheRoot,
        "classic-turned-off" => [.. trustTheRoot, "--mldsa-verify", "--no-mldsa-verify"],
        "classic-insecure" => [.. trustNothing, "--mldsa-verify"],
        "forged" => [.. trustNothing, "--mldsa-verify"],
        "forged-insecure" => trustNothing,
        "system-tls" => ["--ssl-no-revoke", "--cacert", "root.pem"],
        "check-only" => ["--ssl-no-revoke", "--cacert", "root.pem", "--mldsa-verify"],
        _ => [.. trustTheRoot, "--mldsa-verify"],
    };
    return ["-sS", .. chosen, url];
}

static string ContentOf(JsonElement curlRun, string stream) =>
    curlRun.GetProperty(stream).GetProperty("content").GetString()!;

static string TextOf(CallToolResult result) =>
    result.Content.OfType<TextContentBlock>().Single().Text;
