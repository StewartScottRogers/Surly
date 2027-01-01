// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent serves a page and a compression dictionary (RFC 9842) with surl-mcp, fetches the page
// with curl-mcp with and without the dictionary, and reads what the server says was used.
// Run: dotnet run serve-dictionary.cs -- <case>
//   save      the page with the dictionary and without it (the solution)
//   uses      the server's record of the answers that used the dictionary
//   changed   replace the dictionary while the server runs
//   refused   a value with a key surl does not know
//   http      the same server over plain http, where curl takes no dictionary
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const int CompressedLimit = 200;

string scenario = args.Length > 0 ? args[0] : "save";

// Both hosts may read and write only inside this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);

if (scenario == "refused")
{
    CallToolResult refusal = await StartServerAsync("/template.html;path=/pages/*");
    Console.WriteLine($"tool error {refusal.IsError is true}");
    Console.WriteLine(TextOf(refusal));
    return 0;
}

await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);
CallToolResult started = await StartServerAsync("/template.html;match=/pages/*;id=diner");
JsonElement server = started.StructuredContent!.Value;
string serverId = server.GetProperty("server_id").GetString()!;
string serverUrl = server.GetProperty("bound_urls")[0].GetString()!;
string templateUrl = $"{serverUrl}template.html";
string pageUrl = $"{serverUrl}pages/monday.html";

// The folder curl keeps dictionaries in, one for each case.
string[] keepDictionaries = ["--compression-dictionary", $"dicts-{scenario}"];
await RunCurlAsync([.. keepDictionaries, "-s", "-o", "template.html", templateUrl]);

switch (scenario)
{
    case "save":
        Console.WriteLine($"with the dictionary: {await FetchPageAsync(keepDictionaries)}");
        Console.WriteLine($"without it: {await FetchPageAsync([])}");
        break;
    case "uses":
        await FetchPageAsync(keepDictionaries);
        await FetchPageAsync([]);
        await PrintDictionaryUsesAsync();
        break;
    case "changed":
        await ReplaceTheDictionaryAsync();
        Console.WriteLine($"old copy: {await FetchPageAsync(keepDictionaries)}");
        await RunCurlAsync([.. keepDictionaries, "-s", "-o", "template.html", templateUrl]);
        Console.WriteLine($"new copy: {await FetchPageAsync(keepDictionaries)}");
        break;
    case "http":
        Console.WriteLine($"with the option: {await FetchPageAsync(keepDictionaries)}");
        break;
    default:
        throw new ArgumentException($"unknown case {scenario}");
}

return 0;

// files holds the pages in memory; the dictionary is one of them, named by surl's own option.
async Task<CallToolResult> StartServerAsync(string dictionaryOption) =>
    await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { scenario == "http" ? "http://127.0.0.1:0" : "https://127.0.0.1:0" },
        ["arguments"] = new[] { "--cert", "server.pem", "--key", "server.key", "--compression-dictionary", dictionaryOption },
        ["files"] = new Dictionary<string, string>
        {
            ["template.html"] = File.ReadAllText("site/template.html"),
            ["pages/monday.html"] = File.ReadAllText("site/pages/monday.html"),
        },
    });

// -w "%{size_download}" is what crossed the network; the file is the page after curl decoded it.
async Task<string> FetchPageAsync(string[] dictionaryOptions)
{
    JsonElement answer = await RunCurlAsync(
        [.. dictionaryOptions, "-s", "-o", "monday.html", "-w", "%{size_download}", pageUrl]);
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    int byteCount = int.Parse(answer.GetProperty("standardOutput").GetProperty("content").GetString()!);
    string size = byteCount < CompressedLimit ? $"under {CompressedLimit}" : $"{byteCount}";
    bool isIntact = File.ReadAllText("monday.html") == File.ReadAllText("site/pages/monday.html");
    return $"exit code {exitCode}, {size} bytes, page intact {isIntact}";
}

async Task ReplaceTheDictionaryAsync()
{
    await surl.CallToolAsync("put_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/template.html",
        ["text"] = File.ReadAllText("site/template.html") + "<!-- reprinted -->\n",
    });
}

async Task PrintDictionaryUsesAsync()
{
    CallToolResult result = await surl.CallToolAsync("run_store_operation", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["store"] = "compression_dictionaries",
        ["operation"] = "read_uses",
    });
    JsonElement uses = result.StructuredContent!.Value.GetProperty("result").GetProperty("uses");
    foreach (JsonElement use in uses.EnumerateArray())
    {
        Console.WriteLine(
            $"{use.GetProperty("path")} used {use.GetProperty("dictionary_path")} as {use.GetProperty("coding")}, " +
            $"{use.GetProperty("original_bytes")} bytes before");
    }

    Console.WriteLine($"answers that used a dictionary: {uses.GetArrayLength()}");
}

// curl-mcp's curl tool takes curl's own command line and answers JSON. --cacert trusts the server's certificate.
async Task<JsonElement> RunCurlAsync(string[] commandLine)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = (string[])["--cacert", "server.pem", .. commandLine],
    });
    using JsonDocument answer = JsonDocument.Parse(TextOf(result));
    return answer.RootElement.Clone();
}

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

static string TextOf(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;
