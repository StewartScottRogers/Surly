// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tests a pipeline step against a full disk: surl-mcp serves one store over FTP and HTTP with
// /archive out of space; curl-mcp's curl tool uploads the export over FTP, its transfer tool reads the
// path back over HTTP as the next step would, and read_file looks in the store.
// Run: dotnet run program.cs -- <case>
//   archive    upload the export to /archive (the default)
//   incoming   upload it to /incoming, which has room
//   big        upload a 300,000-byte export to /incoming, which has 100,000 bytes of room
//   last-night upload nothing; the next step reads last night's export
//   http-put   upload the export to /archive over HTTP instead (curl -T to the http:// listener)
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string LastNightsExport = "id,total\n1,1180\n2,940\n";

string scenario = args.Length > 0 ? args[0] : "archive";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The export to upload, in the folder: tonight's, or one too big for the room left.
string exportFile = "export.csv";
if (scenario == "big")
{
    exportFile = "big.csv";
    byte[] bigExport = new byte[300_000];
    new Random(7).NextBytes(bigExport);
    File.WriteAllBytes(exportFile, bigExport);
}

// surl-mcp: one store in memory behind an FTP and an HTTP listener; /archive full, 100,000 bytes a file elsewhere.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "ftp://127.0.0.1:0", "http://127.0.0.1:0" },
    ["arguments"] = new[] { "--allow-anonymous", "--allow-uploads", "--max-filesize", "100000", "--fault", "out-of-space;path=/archive" },
    ["files"] = new Dictionary<string, string>
    {
        ["archive/2026-11-19.csv"] = LastNightsExport,
        ["incoming/README.txt"] = "drop exports here\n",
    },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
JsonElement boundUrls = startedServer.GetProperty("bound_urls");
string ftpUrl = boundUrls[0].GetString()!;
string httpUrl = boundUrls[1].GetString()!;
string exportPath = scenario switch
{
    "big" => "incoming/big.csv",
    "incoming" => "incoming/2026-11-20.csv",
    "last-night" => "archive/2026-11-19.csv",
    _ => "archive/2026-11-20.csv",
};

if (scenario != "last-night")
{
    await UploadTheExportAsync();
}

await ReadThePathAsTheNextStepAsync();
await PrintWhatTheStoreHoldsAsync();
await PrintAppliedFaultsAsync();
return 0;

// curl-mcp: the uploader. Any nonzero exitCode is a failed upload.
async Task UploadTheExportAsync()
{
    string[] curlArguments = scenario == "http-put"
        ? ["-sS", "-f", "-w", "%{http_code} ", "-T", exportFile, httpUrl + exportPath]
        : ["-sS", "-T", exportFile, ftpUrl + exportPath];
    CallToolResult uploaded = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    using JsonDocument answer = JsonDocument.Parse(uploaded.Content.OfType<TextContentBlock>().Single().Text);
    JsonElement curlRun = answer.RootElement;
    string standardOutput = curlRun.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string standardError = curlRun.GetProperty("standardError").GetProperty("content").GetString()!;
    string curlSaid = (standardOutput + standardError).Replace("\r", "").Trim();
    string toolError = uploaded.IsError == true ? "yes" : "no";
    string saidSuffix = curlSaid.Length > 0 ? ", " + curlSaid : "";
    Console.WriteLine($"upload /{exportPath}: exitCode {curlRun.GetProperty("exitCode")}, tool error {toolError}{saidSuffix}");
}

// curl-mcp: the next step, reading the same path over HTTP.
async Task ReadThePathAsTheNextStepAsync()
{
    CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = httpUrl + exportPath });
    using JsonDocument answer = JsonDocument.Parse(fetched.Content.OfType<TextContentBlock>().Single().Text);
    JsonElement transfer = answer.RootElement;
    JsonElement body = transfer.GetProperty("body");
    string content = body.ValueKind == JsonValueKind.Object ? body.GetProperty("content").GetString()! : "";
    string toolError = fetched.IsError == true ? "yes" : "no";
    Console.WriteLine($"next step: statusCode {transfer.GetProperty("statusCode")}, tool error {toolError}, {DescribeBody(content)}");
}

string DescribeBody(string content)
{
    if (content.Length == 0)
    {
        return "no body";
    }

    string expectedExport = scenario == "last-night" ? LastNightsExport : File.ReadAllText(exportFile);
    if (content == expectedExport)
    {
        return "the export";
    }

    return $"body \"{content.TrimEnd()}\"";
}

// surl-mcp: what the store holds at that path.
async Task PrintWhatTheStoreHoldsAsync()
{
    CallToolResult read = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/" + exportPath,
    });
    if (read.IsError == true)
    {
        Console.WriteLine($"store: {read.Content.OfType<TextContentBlock>().First().Text}");
        return;
    }

    Console.WriteLine($"store: {read.StructuredContent!.Value.GetProperty("byte_count")} bytes at /{exportPath}");
}

// surl-mcp: every time the rule acted, and on what.
async Task PrintAppliedFaultsAsync()
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "fault_applied" },
    });
    List<string> appliedFaults = events.StructuredContent!.Value.GetProperty("events").EnumerateArray()
        .Select(fault => $"{fault.GetProperty("rule_id").GetString()} {fault.GetProperty("fault_kind").GetString()} {fault.GetProperty("target").GetString()}")
        .ToList();
    string faultList = appliedFaults.Count == 0 ? "none" : string.Join(", ", appliedFaults);
    Console.WriteLine($"fault_applied: {faultList}");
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
