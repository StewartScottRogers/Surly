// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent serves a firmware image over TFTP and HTTP with surl-mcp and fetches it both ways with curl-mcp.
// Run: dotnet run firmware-over-http.cs -- <case>
//   fetch     a 1300-byte image over both, compared with what the server holds (the default)
//   exact     an image of exactly 1024 bytes, two full blocks
//   missing   ask both for an image that is not there
//   write     send a file to both
#:package ModelContextProtocol.Core@2.4.0

using System.Security.Cryptography;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "fetch";
bool isExactlyTwoBlocks = scenario == "exact";
int imageSize = isExactlyTwoBlocks ? 1024 : 1300;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl-mcp: one server, two listeners, one store. Binary content goes in as base64.
byte[] image = RandomNumberGenerator.GetBytes(imageSize);
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "tftp://127.0.0.1:0", "http://127.0.0.1:0" },
    ["files_base64"] = new Dictionary<string, string> { ["firmware.bin"] = Convert.ToBase64String(image) },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string tftpRoot = startedServer.GetProperty("bound_urls")[0].GetString()!;
string httpRoot = startedServer.GetProperty("bound_urls")[1].GetString()!;

// Whether any call was a tool error: the program exits 1 if one was.
bool wasAnyToolError = false;

switch (scenario)
{
    case "missing":
        await AskBothForAMissingImageAsync();
        break;
    case "write":
        await SendAFileToBothAsync();
        break;
    default:
        await FetchOverBothAndCompareAsync();
        break;
}

Console.WriteLine($"tool error: {(wasAnyToolError ? "yes" : "no")}");
return wasAnyToolError ? 1 : 0;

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

// curl-mcp answers in text, as JSON; a binary body comes back as base64.
async Task<JsonElement> CallCurlToolAsync(string tool, Dictionary<string, object?> arguments)
{
    CallToolResult result = await curl.CallToolAsync(tool, arguments);
    wasAnyToolError |= result.IsError == true;
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

Task<JsonElement> TransferAsync(string url) =>
    CallCurlToolAsync("transfer", new Dictionary<string, object?> { ["url"] = url });

async Task AskBothForAMissingImageAsync()
{
    JsonElement overTftp = await TransferAsync(tftpRoot + "nope.bin");
    JsonElement tftpFailure = overTftp.GetProperty("failure");
    Console.WriteLine($"tftp: {tftpFailure.GetProperty("kind")}, {tftpFailure.GetProperty("text")}");

    JsonElement overHttp = await TransferAsync(httpRoot + "nope.bin");
    Console.WriteLine($"http: {overHttp.GetProperty("statusCode")} failure {overHttp.GetProperty("failure").GetRawText()}");
}

// The curl tool takes a command line; a file to send has to be inside CURL_MCP_ROOT.
async Task SendAFileToBothAsync()
{
    foreach (string url in new[] { tftpRoot + "up.txt", httpRoot + "up.txt" })
    {
        JsonElement answer = await CallCurlToolAsync("curl", new Dictionary<string, object?>
        {
            ["args"] = new[] { "-s", "-f", "-T", "up.txt", url },
        });
        Console.WriteLine($"{new Uri(url).Scheme}: exit {answer.GetProperty("exitCode")}");
    }
}

async Task FetchOverBothAndCompareAsync()
{
    JsonElement overTftp = await TransferAsync(tftpRoot + "firmware.bin");
    JsonElement overHttp = await TransferAsync(httpRoot + "firmware.bin");
    ReportTransfer("tftp", overTftp);
    ReportTransfer("http", overHttp);

    string tftpBase64 = BodyBase64(overTftp);
    string httpBase64 = BodyBase64(overHttp);
    Console.WriteLine(tftpBase64 == httpBase64 ? "identical" : "different");

    // What the server holds, read back from its store.
    CallToolResult held = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/firmware.bin",
    });
    string storedBase64 = held.StructuredContent!.Value.GetProperty("base64").GetString()!;
    Console.WriteLine(storedBase64 == tftpBase64 ? "same as the store" : "not the store");
}

static void ReportTransfer(string scheme, JsonElement answer)
{
    JsonElement body = answer.GetProperty("body");
    Console.WriteLine($"{scheme}: status {answer.GetProperty("statusCode")}, {body.GetProperty("totalBytes")} bytes, base64 {body.GetProperty("isBase64")}");
}

static string BodyBase64(JsonElement answer) =>
    answer.GetProperty("body").GetProperty("content").GetString()!;
