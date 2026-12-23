// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent downloads a release through curl-mcp's curl tool with --sigstore-bundle and keeps it only when
// curl exits 0; surl-mcp serves the release and, in some scenarios, changes it.
// Run: dotnet run fetch-signed.cs -- <case>
//   signed          download tool-2.4.1.bin and check its bundle names the expected signer (the default)
//   other-signer    expect a signer the bundle's certificate does not name
//   changed         keep a good copy, change the served file with put_file, and download it again
//   to-stdout       download the changed file with no -o, so standardOutput is all the answer could hold
//   no-root         give the bundle and the identity but no root to trust
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string ReleaseName = "tool-2.4.1.bin";
const string BundleFile = "tool-2.4.1.bin.sigstore.json";
const string TrustedRoot = "trusted-root.json";
const string ExpectedSigner = "release@example.org";
const string ExpectedIssuer = "https://issuer.example.org";

string scenario = args.Length > 0 ? args[0] : "signed";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string> { [ReleaseName] = "tool 2.4.1, as released\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

string[] signerChecks = ["--sigstore-bundle", BundleFile, "--sigstore-identity", ExpectedSigner,
    "--sigstore-issuer", ExpectedIssuer, "--sigstore-trusted-root", TrustedRoot];

return scenario switch
{
    "other-signer" => await DownloadSignedReleaseAsync(
        ["--sigstore-bundle", BundleFile, "--sigstore-identity", "someone@example.org", "--sigstore-trusted-root", TrustedRoot],
        saveAs: "tool-2.4.1-other-signer.bin"),
    "changed" => await DownloadAgainAfterTheServedFileChangesAsync(),
    "to-stdout" => await DownloadTheChangedFileToStandardOutputAsync(),
    "no-root" => await DownloadSignedReleaseAsync(
        ["--sigstore-bundle", BundleFile, "--sigstore-identity", ExpectedSigner],
        saveAs: "tool-2.4.1-no-root.bin"),
    _ => await DownloadSignedReleaseAsync(signerChecks),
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

async Task ChangeTheServedReleaseAsync()
{
    await surl.CallToolAsync("put_file", new Dictionary<string, object?>
    {
        ["server_id"] = startedServer.GetProperty("server_id").GetString(),
        ["path"] = "/" + ReleaseName,
        ["text"] = "tool 2.4.1, as released, and something added\n",
    });
}

async Task<int> DownloadAgainAfterTheServedFileChangesAsync()
{
    await DownloadSignedReleaseAsync(signerChecks);
    await ChangeTheServedReleaseAsync();

    return await DownloadSignedReleaseAsync(signerChecks);
}

async Task<int> DownloadTheChangedFileToStandardOutputAsync()
{
    await ChangeTheServedReleaseAsync();

    JsonElement answer = await RunCurlAsync(["-fsS", .. signerChecks, serverUrl + ReleaseName]);
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    string printedBytes = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    Console.WriteLine($"exitCode {exitCode}, standardOutput held {printedBytes.Length} characters");
    return exitCode;
}

// curl writes the release under its own name only after every Sigstore check passes, so the agent
// downloads straight to that name: a refusal leaves the file, or a good copy saved earlier, untouched.
async Task<int> DownloadSignedReleaseAsync(string[] sigstoreOptions, string saveAs = ReleaseName)
{
    JsonElement answer = await RunCurlAsync(["-fsS", .. sigstoreOptions, "-o", saveAs, serverUrl + ReleaseName]);
    int exitCode = answer.GetProperty("exitCode").GetInt32();

    bool isRefused = exitCode != 0;
    if (isRefused)
    {
        string failureKind = answer.GetProperty("failure").GetProperty("kind").GetString()!;
        string curlError = answer.GetProperty("standardError").GetProperty("content").GetString()!;
        string firstErrorLine = curlError.Split('\n')[0].TrimEnd();
        Console.WriteLine($"refused {ReleaseName}: exitCode {exitCode}, failure {failureKind}");
        Console.WriteLine(firstErrorLine);
        Console.WriteLine($"on disk: {saveAs} {DescribeOnDisk(saveAs)}");
        return exitCode;
    }

    long savedBytes = new FileInfo(saveAs).Length;
    Console.WriteLine($"kept {saveAs}: exitCode 0, {savedBytes} bytes, signed by {ExpectedSigner}");
    return 0;
}

// The curl tool answers in text, as JSON; a nonzero exit is a tool error but the answer is the same shape.
async Task<JsonElement> RunCurlAsync(string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

static string DescribeOnDisk(string file) => File.Exists(file) ? File.ReadAllText(file).TrimEnd() : "missing";
