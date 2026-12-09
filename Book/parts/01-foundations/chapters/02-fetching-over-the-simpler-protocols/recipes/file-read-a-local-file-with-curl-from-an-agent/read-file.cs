// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent reads a local file with a file:// URL through curl-mcp, over the official MCP SDK.
// Run: dotnet run read-file.cs [-- save|missing|relative|outside]
//   (no argument) read data/hello.txt and print it
//   save          read it with -o and print the saved copy
//   missing       read a file that is not there
//   relative      read a file:// URL whose path is not absolute (curl-mcp refuses it)
//   outside       read a file in a folder beside the one curl-mcp is confined to
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "read";

// curl-mcp is confined to this folder: CURL_MCP_ROOT names it.
string workingFolder = Directory.GetCurrentDirectory();
Directory.CreateDirectory("data");
File.WriteAllText("data/hello.txt", "hello from a file\n");

var transportOptions = new StdioClientTransportOptions
{
    Name = "curl-mcp",
    Command = "curl-mcp",
    EnvironmentVariables = new Dictionary<string, string?> { ["CURL_MCP_ROOT"] = workingFolder },
};
await using McpClient curl = await McpClient.CreateAsync(new StdioClientTransport(transportOptions));

string helloUrl = new Uri(Path.Combine(workingFolder, "data", "hello.txt")).AbsoluteUri;

switch (scenario)
{
    case "read":
        JsonElement read = await RunCurlAsync(curl, ["-s", helloUrl]);
        Console.WriteLine($"exit: {read.GetProperty("exitCode")}");
        Console.Write(ReadStreamText(read, "standardOutput"));
        break;
    case "save":
        JsonElement saved = await RunCurlAsync(curl, ["-s", "-o", "copy.txt", helloUrl]);
        Console.WriteLine($"exit: {saved.GetProperty("exitCode")}");
        Console.Write(File.ReadAllText("copy.txt"));
        break;
    case "missing":
        string missingUrl = new Uri(Path.Combine(workingFolder, "data", "missing.txt")).AbsoluteUri;
        await ReportFailureAsync(curl, missingUrl);
        break;
    case "relative":
        await ReportFailureAsync(curl, "file://data/hello.txt");
        break;
    case "outside":
        string outsideFolder = Path.Combine(Path.GetTempPath(), "file-url-outside-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(outsideFolder);
        string outsidePath = Path.Combine(outsideFolder, "secret.txt");
        File.WriteAllText(outsidePath, "outside\n");
        try
        {
            await ReportFailureAsync(curl, new Uri(outsidePath).AbsoluteUri);
        }
        finally
        {
            Directory.Delete(outsideFolder, true);
        }
        break;
}

return 0;

static async Task ReportFailureAsync(McpClient curl, string url)
{
    JsonElement answer = await RunCurlAsync(curl, ["-s", url]);

    // A failure names its kind. curl-mcp refuses a path outside its root before it runs curl, so
    // there is no exit code then; when curl ran and failed, the exit code is curl's own.
    string failureKind = answer.GetProperty("failure").GetProperty("kind").GetString()!;
    JsonElement exitCode = answer.GetProperty("exitCode");
    string ranOrNot = exitCode.ValueKind is JsonValueKind.Null ? "curl did not run" : $"exit {exitCode}";
    Console.WriteLine($"{failureKind}: {ranOrNot}");
}

// One curl-mcp call: curl with these arguments. The answer is text, JSON.
static async Task<JsonElement> RunCurlAsync(McpClient curl, string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

static string ReadStreamText(JsonElement answer, string streamName) =>
    answer.GetProperty(streamName).GetProperty("content").GetString()!;
