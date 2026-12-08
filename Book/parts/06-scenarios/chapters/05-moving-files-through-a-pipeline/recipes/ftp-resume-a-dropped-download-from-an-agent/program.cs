// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tests a resuming FTP download: surl-mcp serves an image and drops the connection at the next
// RETR of it; curl-mcp's curl tool resumes from the partial copy in the folder with -C -; read_file and
// get_exchanges then check the copy and what the server was asked.
// Run: dotnet run program.cs -- <case>
//   retry      one curl call with --retry 1 --retry-all-errors (the default)
//   by-hand    two curl calls without --retry
//   whole      the copy in the folder is already the whole image
//   longer     the copy in the folder is a 300,000-byte file
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string CopyName = "image.iso";

string chosenCase = args.Length > 0 ? args[0] : "retry";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The image: 200,000 bytes that repeat from run to run. In the folder, what a download cut off at
// 65,536 bytes leaves behind.
byte[] image = new byte[200_000];
new Random(7).NextBytes(image);
File.WriteAllBytes(CopyName, ChooseStartingCopy(chosenCase, image));

// surl-mcp: an anonymous FTP server in memory, the image put in its store, and one drop at the next RETR.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "ftp://127.0.0.1:0" },
    ["arguments"] = new[] { "--allow-anonymous" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string imageUrl = startedServer.GetProperty("bound_urls")[0].GetString()! + "image.iso";

await surl.CallToolAsync("put_file", new Dictionary<string, object?>
{
    ["server_id"] = serverId,
    ["path"] = "/image.iso",
    ["base64"] = Convert.ToBase64String(image),
});
CallToolResult addedFault = await surl.CallToolAsync("add_fault", new Dictionary<string, object?>
{
    ["server_id"] = serverId,
    ["fault"] = "drop;stage=command;command=RETR;path=/image.iso;times=1",
});
Console.WriteLine($"fault: {addedFault.StructuredContent!.Value.GetProperty("fault_id").GetString()}");

// curl-mcp: -C - resumes from the end of image.iso; -w prints the retries and the bytes this call fetched.
await ResumeTheDownloadAsync();

// surl-mcp: the copy against the server's file, and every REST the server was sent.
await PrintHowTheCopyComparesAsync();

await WaitForExchangesToEndAsync();
List<string> restCommands = await ReadRestCommandsTheServerReceivedAsync();
Console.WriteLine($"server was sent: {string.Join(", ", restCommands)}");

// surl-mcp: every time the rule acted.
await PrintAppliedFaultsAsync();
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

static byte[] ChooseStartingCopy(string caseName, byte[] image)
{
    return caseName switch
    {
        "whole" => image,
        "longer" => new byte[300_000],
        _ => image[..65_536],
    };
}

async Task ResumeTheDownloadAsync()
{
    if (chosenCase == "by-hand")
    {
        await FetchAsync([]);
        await FetchAsync([]);
        return;
    }

    if (chosenCase is "whole" or "longer")
    {
        await FetchAsync([]);
        return;
    }

    await FetchAsync(["--retry", "1", "--retry-all-errors"]);
}

async Task FetchAsync(string[] extraArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = (string[])["-sS", "-C", "-", .. extraArguments, "-o", "image.iso", "-w", "%{num_retries} %{size_download}", imageUrl],
    });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    JsonElement root = answer.RootElement;

    string retriesAndBytes = root.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string errors = root.GetProperty("standardError").GetProperty("content").GetString()!.Replace("\r", "").Trim();
    string errorsSuffix = errors.Length > 0 ? $", {errors}" : "";
    string toolError = result.IsError == true ? "yes" : "no";

    Console.WriteLine($"curl: exitCode {root.GetProperty("exitCode")}, tool error {toolError}, retries and bytes {retriesAndBytes}{errorsSuffix}");
    Console.WriteLine($"copy: {new FileInfo(CopyName).Length} bytes");
}

async Task PrintHowTheCopyComparesAsync()
{
    CallToolResult read = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/image.iso",
    });
    byte[] servedImage = Convert.FromBase64String(read.StructuredContent!.Value.GetProperty("base64").GetString()!);
    byte[] copy = File.ReadAllBytes(CopyName);

    bool isIdenticalToTheServers = copy.AsSpan().SequenceEqual(servedImage);
    string comparison = isIdenticalToTheServers ? "identical to the server's" : "DIFFERENT from the server's";
    Console.WriteLine($"image.iso: {copy.Length} bytes, {comparison}");
}

async Task<List<string>> ReadRestCommandsTheServerReceivedAsync()
{
    CallToolResult exchanges = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    return exchanges.StructuredContent!.Value.GetProperty("exchanges")
        .EnumerateArray()
        .SelectMany(exchange => exchange.GetProperty("chunks").EnumerateArray())
        .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
        .Select(ReadChunkData)
        .Where(data => data.StartsWith("REST "))
        .Select(data => data.Trim())
        .ToList();
}

static string ReadChunkData(JsonElement chunk)
{
    if (!chunk.TryGetProperty("data", out JsonElement data))
    {
        return "";
    }

    return data.GetString() ?? "";
}

async Task PrintAppliedFaultsAsync()
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "fault_applied" },
    });
    foreach (JsonElement appliedFault in events.StructuredContent!.Value.GetProperty("events").EnumerateArray())
    {
        string ruleId = appliedFault.GetProperty("rule_id").GetString()!;
        string faultKind = appliedFault.GetProperty("fault_kind").GetString()!;
        string target = appliedFault.GetProperty("target").GetString()!;
        Console.WriteLine($"fault_applied: {ruleId} {faultKind} {target}");
    }
}

// The server records an exchange's end a moment after its client is done: ask again until every
// exchange it started has ended, for at most 10 s, before reading what it recorded.
async Task WaitForExchangesToEndAsync()
{
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        if (await CountExchangesStillOpenAsync() == 0)
        {
            return;
        }

        await Task.Delay(100);
    }
}

async Task<int> CountExchangesStillOpenAsync()
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_started", "exchange_ended" },
        ["max_events"] = 500,
    });
    JsonElement[] startsAndEnds = events.StructuredContent!.Value.GetProperty("events").EnumerateArray().ToArray();
    int startedCount = startsAndEnds.Count(exchangeEvent => exchangeEvent.GetProperty("kind").GetString() == "exchange_started");
    int endedCount = startsAndEnds.Length - startedCount;
    return startedCount - endedCount;
}
