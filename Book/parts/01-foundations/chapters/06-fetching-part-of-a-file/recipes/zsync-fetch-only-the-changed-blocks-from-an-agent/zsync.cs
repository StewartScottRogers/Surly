// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent updates its old copy of notes.txt to the version surl-mcp serves: it downloads the
// control file published beside it, runs curl --zsync through curl-mcp's curl tool, checks the
// result against the server's file and reads back the requests the server received.
// Run: dotnet run zsync.cs -- <scenario>
//   changed       the old copy differs in block 3 only (the default)
//   up-to-date    --zsync-seed names a copy that already holds every block
//   other-version the URL serves a version the control file does not describe
//   not-control   --zsync names a file that is not a control file
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "changed";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// 64 bytes in four blocks of 16. The old copy differs from the new version in block 3 only, and
// notes-v3.txt is a third version the control file does not describe.
const string NewVersion = "block 1 is same\nblock 2 is same\nblock 3 changed\nblock 4 is same\n";
const string OldVersion = "block 1 is same\nblock 2 is same\nblock 3 was old\nblock 4 is same\n";
const string ThirdVersion = "block 1 is same\nblock 2 is same\nblock 3 redone.\nblock 4 is same\n";

// surl-mcp: the new notes.txt, the control file zsyncmake would write for it, and the third version.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files_base64"] = new Dictionary<string, string>
    {
        ["notes.txt"] = Convert.ToBase64String(Encoding.ASCII.GetBytes(NewVersion)),
        ["notes.txt.zsync"] = Convert.ToBase64String(ControlFileForTheNewVersion()),
        ["notes-v3.txt"] = Convert.ToBase64String(Encoding.ASCII.GetBytes(ThirdVersion)),
    },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

// The agent's old copy, under the name the control file's Filename header gives.
File.WriteAllText("notes.txt", OldVersion);

// The control file is published beside the file; the agent saves it first, with an ordinary download.
CallToolResult controlFileResult = await curl.CallToolAsync("curl", new Dictionary<string, object?>
{
    ["args"] = new[] { "-s", "-S", "-o", "notes.txt.zsync", serverUrl + "notes.txt.zsync" },
});
Console.WriteLine($"control file: exit {ParseToolAnswer(controlFileResult).GetProperty("exitCode")}");

string fileName = scenario == "other-version" ? "notes-v3.txt" : "notes.txt";
string outputName = scenario == "other-version" ? "notes-v3.txt" : "notes-new.txt";
string controlFileName = scenario == "not-control" ? "notes.txt" : "notes.txt.zsync";
File.Delete(outputName);

// -s keeps the progress meter out and -S lets an error message through; -w prints the status, the
// Content-Range and the bytes downloaded at the end.
List<string> curlArguments = ["--zsync", controlFileName, "-s", "-S", "-o", outputName, "-w", "%{http_code} %header{content-range} %{size_download}\n"];
if (scenario == "up-to-date")
{
    File.WriteAllText("current.txt", NewVersion);
    curlArguments.AddRange(["--zsync-seed", "current.txt"]);
}

curlArguments.Add(serverUrl + fileName);
CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments.ToArray() });
JsonElement answer = ParseToolAnswer(result);
bool isToolError = result.IsError == true;
JsonElement failure = answer.GetProperty("failure");
string failureKind = failure.ValueKind == JsonValueKind.Null ? "null" : failure.GetProperty("kind").GetString()!;
Console.WriteLine($"exitCode: {answer.GetProperty("exitCode")}");
Console.Write($"standardOutput: {answer.GetProperty("standardOutput").GetProperty("content").GetString()}");
Console.WriteLine($"failure: {failureKind}, tool error: {(isToolError ? "yes" : "no")}");
if (isToolError)
{
    string standardError = answer.GetProperty("standardError").GetProperty("content").GetString()!;
    string lastErrorLine = standardError.TrimEnd().Split('\n')[^1].TrimEnd('\r');
    Console.WriteLine($"standardError: {lastErrorLine}");
    Console.WriteLine(File.Exists(outputName) ? $"{outputName} written" : $"no {outputName}");
    return 1;
}

// The agent's check: the new copy is byte for byte the file the server holds.
bool isIdentical = File.ReadAllText(outputName) == NewVersion;
Console.WriteLine($"{outputName}: {(isIdentical ? "identical to" : "differs from")} the server's notes.txt");

// The control file's request, then, if curl needed any block, the request for the file and its range.
int linesToWaitFor = scenario == "changed" ? 3 : 1;
List<string> receivedLines = await WaitForTheRequestsTheServerReceivedAsync(linesToWaitFor);
Console.WriteLine("server received:");
foreach (string requestLine in receivedLines)
{
    Console.WriteLine($"  {requestLine}");
}

return isIdentical ? 0 : 1;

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

// The control file for the new version: a header, an empty line, then for each of the four blocks
// 2 bytes of the rolling checksum and 4 of MD4, as Hash-Lengths: 1,2,4 says. zsyncmake computes them;
// they are written out here so the program needs no MD4 of its own.
static byte[] ControlFileForTheNewVersion()
{
    const string Header =
        "zsync: 0.6.2\n" +
        "Filename: notes.txt\n" +
        "Blocksize: 16\n" +
        "Length: 64\n" +
        "Hash-Lengths: 1,2,4\n" +
        "SHA-1: e7aeb7794262ecb221007c8152c2c6cb02426378\n" +
        "\n";
    byte[] blockChecksums =
    [
        0x2E, 0x06, 0x9E, 0x12, 0xCA, 0xAB,
        0x2E, 0x10, 0x5D, 0xC2, 0x41, 0xE9,
        0x2F, 0x08, 0x65, 0x9B, 0xFC, 0xC9,
        0x2E, 0x24, 0xEA, 0xC5, 0x65, 0xB5,
    ];
    return [.. Encoding.ASCII.GetBytes(Header), .. blockChecksums];
}

// The server's side: get_exchanges holds each request head it received. The record can trail the
// client by a moment, so ask again until the expected lines are there, for up to 10 s.
async Task<List<string>> WaitForTheRequestsTheServerReceivedAsync(int linesToWaitFor)
{
    List<string> requestLines = await RequestAndRangeLinesInTheServerRecordAsync();
    Stopwatch waited = Stopwatch.StartNew();
    while (requestLines.Count < linesToWaitFor && waited.Elapsed.TotalSeconds < 10)
    {
        await Task.Delay(100);
        requestLines = await RequestAndRangeLinesInTheServerRecordAsync();
    }

    return requestLines;
}

async Task<List<string>> RequestAndRangeLinesInTheServerRecordAsync()
{
    CallToolResult seen = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    return seen.StructuredContent!.Value.GetProperty("exchanges").EnumerateArray()
        .SelectMany(exchange => exchange.GetProperty("chunks").EnumerateArray())
        .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
        .SelectMany(chunk => chunk.GetProperty("data").GetString()!.Split("\r\n"))
        .Where(line => line.StartsWith("GET ") || line.StartsWith("Range: "))
        .ToList();
}

static JsonElement ParseToolAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
