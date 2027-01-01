// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent fetches a script through curl-mcp's curl tool with --compression-dictionary, and
// compares the bytes that crossed the network with a plain fetch of the same file. The site is
// dict-server.py on the port given; surl-mcp's start_server shows a server that offers no dictionary.
// Run: dotnet run fetch-with-dictionary.cs -- <case> <port of dict-server.py>
//   compare   store app.v1.js as the dictionary, then fetch app.v2.js with it and without it
//   store     fetch app.v1.js, then list the folder curl stored it in
//   dcz       fetch app.v2.js as dcz, the Zstandard form
//   outside   fetch /lib.js, a URL the dictionary's match pattern does not cover
//   wrong     fetch app.v2.js compressed against a dictionary curl did not offer
//   surl      the same two fetches from a surl-mcp server
//   transfer  fetch app.v2.js with curl-mcp's transfer tool
//   http      fetch twice over plain http from a surl-mcp server that offers a dictionary
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args[0];
int sitePort = int.Parse(args[1]);
string siteUrl = $"https://127.0.0.1:{sitePort}";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// The site writes each request it gets to dict.log; this run prints only the lines it added.
int siteLogLinesBefore = CountSiteLogLines();

CurlAnswer lastAnswer = scenario switch
{
    "compare" => await CompareWithPlainFetchAsync(curl, siteUrl),
    "store" => await ListTheStoreAsync(curl, siteUrl),
    "dcz" => await FetchAsZstandardAsync(curl, siteUrl),
    "outside" => await FetchOutsideTheMatchAsync(curl, siteUrl),
    "wrong" => await FetchAgainstTheWrongDictionaryAsync(curl, siteUrl),
    "surl" => await FetchFromSurlAsync(curl, workingFolder),
    "transfer" => await FetchWithTransferAsync(curl, siteUrl),
    "http" => await FetchOverPlainHttpAsync(curl, workingFolder),
    _ => throw new ArgumentException($"no such case: {scenario}"),
};

foreach (string siteLogLine in ReadSiteLogLinesSince(siteLogLinesBefore))
{
    Console.WriteLine(siteLogLine);
}

return lastAnswer.IsError ? 1 : 0;

// The solution: the dictionary first, then the new version with it and without it.
static async Task<CurlAnswer> CompareWithPlainFetchAsync(McpClient curl, string siteUrl)
{
    await StoreTheDictionaryAsync(curl, siteUrl, "dicts");

    CurlAnswer withDictionary = await RunCurlAsync(curl,
        ["--compression-dictionary", "dicts", "-s", "-o", "app.v2.js", "-w", "%{size_download}", $"{siteUrl}/app.v2.js"]);
    PrintSizeAndContent("with the dictionary", withDictionary, "app.v2.js");

    CurlAnswer withoutDictionary = await RunCurlAsync(curl,
        ["-s", "-o", "plain.js", "-w", "%{size_download}", $"{siteUrl}/app.v2.js"]);
    PrintSizeAndContent("without it", withoutDictionary, "plain.js");
    return withoutDictionary;
}

static async Task<CurlAnswer> ListTheStoreAsync(McpClient curl, string siteUrl)
{
    CurlAnswer stored = await StoreTheDictionaryAsync(curl, siteUrl, "dicts-store");
    IEnumerable<string> storedFiles = Directory
        .GetFiles("dicts-store")
        .Select(Path.GetFileName)
        .Order(StringComparer.Ordinal)!;
    foreach (string storedFile in storedFiles)
    {
        Console.WriteLine($"dicts-store/{storedFile}");
    }

    string dictionaryFile = Directory.GetFiles("dicts-store", "*.dictionary").Single();
    bool isTheOfferedFile = File.ReadAllBytes(dictionaryFile).SequenceEqual(File.ReadAllBytes("site/app.v1.js"));
    Console.WriteLine($"the .dictionary file matches site/app.v1.js: {isTheOfferedFile}");
    return stored;
}

static async Task<CurlAnswer> FetchAsZstandardAsync(McpClient curl, string siteUrl)
{
    await StoreTheDictionaryAsync(curl, siteUrl, "dicts-dcz");
    CurlAnswer zstandard = await RunCurlAsync(curl,
        ["--compression-dictionary", "dicts-dcz", "-s", "-o", "dcz.js", "-w", "%{size_download}", $"{siteUrl}/app.v2.js?coding=dcz"]);
    PrintSizeAndContent("with the dictionary, as dcz", zstandard, "dcz.js");
    return zstandard;
}

static async Task<CurlAnswer> FetchOutsideTheMatchAsync(McpClient curl, string siteUrl)
{
    await StoreTheDictionaryAsync(curl, siteUrl, "dicts-outside");
    CurlAnswer outside = await RunCurlAsync(curl,
        ["--compression-dictionary", "dicts-outside", "-s", "-o", "lib.js", "-w", "%{http_code}", $"{siteUrl}/lib.js"]);
    Console.WriteLine($"/lib.js: exitCode {outside.ExitCode}, status {outside.StandardOutput}");
    return outside;
}

static async Task<CurlAnswer> FetchAgainstTheWrongDictionaryAsync(McpClient curl, string siteUrl)
{
    await StoreTheDictionaryAsync(curl, siteUrl, "dicts-wrong");
    CurlAnswer wrong = await RunCurlAsync(curl,
        ["--compression-dictionary", "dicts-wrong", "-sS", "-o", "wrong.js", $"{siteUrl}/app.v2.js?coding=wrong-hash"]);
    Console.WriteLine($"exitCode {wrong.ExitCode}, isError {wrong.IsError}, failure {wrong.FailureKind}");
    Console.WriteLine($"standardError: {wrong.StandardError.TrimEnd()}");
    return wrong;
}

// surl-mcp serves the same two files from memory; given no dictionary option, it sends no Use-As-Dictionary.
static async Task<CurlAnswer> FetchFromSurlAsync(McpClient curl, string workingFolder)
{
    await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "https://127.0.0.1:0" },
        ["arguments"] = new[] { "--cert", "server.pem", "--key", "server.key" },
        ["files"] = new Dictionary<string, string>
        {
            ["app.v1.js"] = File.ReadAllText("site/app.v1.js"),
            ["app.v2.js"] = File.ReadAllText("site/app.v2.js"),
        },
    });
    JsonElement server = started.StructuredContent!.Value;
    string serverId = server.GetProperty("server_id").GetString()!;
    string surlUrl = server.GetProperty("bound_urls")[0].GetString()!.TrimEnd('/');

    await RunCurlAsync(curl, ["--compression-dictionary", "dicts-surl", "-s", "-o", "from-surl.v1.js", $"{surlUrl}/app.v1.js"]);
    CurlAnswer fromSurl = await RunCurlAsync(curl,
        ["--compression-dictionary", "dicts-surl", "-s", "-o", "from-surl.js", "-w", "%{size_download}", $"{surlUrl}/app.v2.js"]);
    PrintSizeAndContent("from surl", fromSurl, "from-surl.js");

    int storedFileCount = Directory.Exists("dicts-surl") ? Directory.GetFiles("dicts-surl").Length : 0;
    Console.WriteLine($"files in dicts-surl: {storedFileCount}");

    List<string> responseHeads = await ReadResponseHeadsAsync(surl, serverId, expectedCount: 2);
    int offersOfADictionary = responseHeads.Count(head => head.Contains("use-as-dictionary:", StringComparison.OrdinalIgnoreCase));
    Console.WriteLine($"surl's responses: {responseHeads.Count}, with Use-As-Dictionary: {offersOfADictionary}");
    return fromSurl;
}

// surl-mcp offers app.v1.js as a dictionary over plain http; curl takes no dictionary from it.
static async Task<CurlAnswer> FetchOverPlainHttpAsync(McpClient curl, string workingFolder)
{
    await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["arguments"] = new[] { "--compression-dictionary", "/app.v1.js;match=/app.*.js;id=app" },
        ["files"] = new Dictionary<string, string> { ["app.v1.js"] = File.ReadAllText("site/app.v1.js") },
    });
    string url = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()! + "app.v1.js";

    CurlAnswer first = await RunCurlAsync(curl, ["--compression-dictionary", "dicts-http", "-s", "-o", "http.js", "-w", "%header{use-as-dictionary}", url]);
    Console.WriteLine($"offered: {first.StandardOutput}");
    CurlAnswer second = await RunCurlAsync(curl, ["--compression-dictionary", "dicts-http", "-s", "-o", "http.js", "-w", "%{size_download}", url]);
    int storedFileCount = Directory.Exists("dicts-http") ? Directory.GetFiles("dicts-http").Length : 0;
    Console.WriteLine($"over http: {second.StandardOutput} bytes, files in dicts-http: {storedFileCount}");
    return second;
}

// transfer has no field for a dictionary store, so it names none.
static async Task<CurlAnswer> FetchWithTransferAsync(McpClient curl, string siteUrl)
{
    CallToolResult result = await curl.CallToolAsync("transfer", new Dictionary<string, object?>
    {
        ["url"] = $"{siteUrl}/app.v2.js?transfer",
        ["caFile"] = "server.pem",
    });
    using JsonDocument answer = JsonDocument.Parse(ReadAnswerText(result));
    string body = answer.RootElement.GetProperty("body").GetProperty("content").GetString()!;
    bool isWhole = body == File.ReadAllText("site/app.v2.js");
    Console.WriteLine($"transfer: statusCode {answer.RootElement.GetProperty("statusCode")}, {Encoding.UTF8.GetByteCount(body)} bytes, whole {isWhole}");
    return new CurlAnswer(0, "", "", "", result.IsError is true);
}

static async Task<CurlAnswer> StoreTheDictionaryAsync(McpClient curl, string siteUrl, string storeFolder)
{
    CurlAnswer stored = await RunCurlAsync(curl,
        ["--compression-dictionary", storeFolder, "-s", "-o", $"{storeFolder}.v1.js", $"{siteUrl}/app.v1.js"]);
    Console.WriteLine($"app.v1.js: exitCode {stored.ExitCode}");
    return stored;
}

// -w "%{size_download}" is the bytes that crossed the network; the file is what curl wrote after decoding.
static void PrintSizeAndContent(string label, CurlAnswer answer, string writtenFile)
{
    bool isWhole = File.Exists(writtenFile) && File.ReadAllBytes(writtenFile).SequenceEqual(File.ReadAllBytes("site/app.v2.js"));
    Console.WriteLine($"{label}: exitCode {answer.ExitCode}, {answer.StandardOutput} bytes, {writtenFile} matches site/app.v2.js: {isWhole}");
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

// Every server here has the certificate in server.pem, so every command trusts it. HTTP/1.1 keeps the
// heads get_exchanges records readable text.
// curl-mcp's curl tool takes curl's own command line and answers exitCode, standardOutput,
// standardError and, for a failure, its kind.
static async Task<CurlAnswer> RunCurlAsync(McpClient curl, List<string> commandLine)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = (string[])["--cacert", "server.pem", "--http1.1", .. commandLine],
    });
    using JsonDocument answer = JsonDocument.Parse(ReadAnswerText(result));
    JsonElement root = answer.RootElement;
    JsonElement failure = root.GetProperty("failure");
    string failureKind = failure.ValueKind is JsonValueKind.Object ? failure.GetProperty("kind").GetString()! : "none";
    return new CurlAnswer(
        root.GetProperty("exitCode").GetInt32(),
        root.GetProperty("standardOutput").GetProperty("content").GetString()!,
        root.GetProperty("standardError").GetProperty("content").GetString()!,
        failureKind,
        result.IsError is true);
}

// The head of every reply surl sent: get_exchanges, asked again until it holds the replies
// expected, since the server's record can trail curl by a moment. At most 10 s.
static async Task<List<string>> ReadResponseHeadsAsync(McpClient surl, string serverId, int expectedCount)
{
    List<string> responseHeads = [];
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["after_exchange_id"] = 0,
        });
        responseHeads = result.StructuredContent!.Value
            .GetProperty("exchanges")
            .EnumerateArray()
            .Select(exchange => exchange
                .GetProperty("chunks")
                .EnumerateArray()
                .Where(chunk => chunk.GetProperty("direction").GetString() == "sent")
                .Select(chunk => chunk.GetProperty("data").GetString()!)
                .FirstOrDefault())
            .OfType<string>()
            .Select(sentText => sentText.Split("\r\n\r\n")[0])
            .ToList();
        if (responseHeads.Count >= expectedCount)
        {
            return responseHeads;
        }

        await Task.Delay(100);
    }

    return responseHeads;
}

static int CountSiteLogLines() => File.Exists("dict.log") ? File.ReadAllLines("dict.log").Length : 0;

static IEnumerable<string> ReadSiteLogLinesSince(int lineCount) =>
    File.Exists("dict.log") ? File.ReadAllLines("dict.log").Skip(lineCount) : [];

static string ReadAnswerText(CallToolResult result) =>
    result.Content.OfType<TextContentBlock>().Single().Text;

record CurlAnswer(int ExitCode, string StandardOutput, string StandardError, string FailureKind, bool IsError);
