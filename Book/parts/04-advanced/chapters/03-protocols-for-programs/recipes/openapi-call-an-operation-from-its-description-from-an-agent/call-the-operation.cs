// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent calls one operation of an OpenAPI 3 description through curl-mcp's curl tool with
// --openapi and --operation, giving each parameter by name. The description is library.yaml in the
// folder curl-mcp is confined to. surl-mcp's start_server serves the folder site for getBook;
// echo-server.py, on the port given, answers every request with a description of it.
// Run: dotnet run call-the-operation.cs -- <case> <port of echo-server.py>
//   call-an-operation   call getBook on a server surl-mcp started (the solution)
//   path-parameter      call getBook on the stand-in, to see the request curl built
//   query-header-cookie call findBooks with a query, a header and a cookie parameter
//   json-body           call addBook, whose parameters are the properties of a JSON body
//   missing-required    call findBooks without its required parameter author
//   relative-server     call getBook without --openapi-server
//   outside-the-root    name a description outside the folder curl-mcp is confined to
//   surl-refuses-the-post  call addBook on a server surl-mcp started
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args[0];
int echoPort = int.Parse(args[1]);
string echoServer = $"http://127.0.0.1:{echoPort}/v1";

// curl-mcp may read and write only inside this folder, which CURL_MCP_ROOT names.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// The parameters the agent was given, by name. Each becomes one name=value element of args, with
// no shell between, so "Ann Lee" needs no quoting.
var bookToFind = new Dictionary<string, string> { ["id"] = "1" };
var booksToFind = new Dictionary<string, string>
{
    ["author"] = "Ann Lee",
    ["X-Request-Id"] = "7",
    ["session"] = "abc",
};
var bookToAdd = new Dictionary<string, string>
{
    ["title"] = "Surly Servers",
    ["year"] = "2026",
    ["inPrint"] = "true",
};

switch (scenario)
{
    case "call-an-operation":
        await CallOnSurlAsync(curl, workingFolder, "getBook", bookToFind, ["-s"]);
        break;
    case "path-parameter":
        PrintAnswer(await CallOperationAsync(curl, ["-s"], "library.yaml", "getBook", echoServer, bookToFind));
        break;
    case "query-header-cookie":
        PrintAnswer(await CallOperationAsync(curl, ["-s"], "library.yaml", "findBooks", echoServer, booksToFind));
        break;
    case "json-body":
        PrintAnswer(await CallOperationAsync(curl, ["-s"], "library.yaml", "addBook", echoServer, bookToAdd));
        break;
    case "missing-required":
        PrintAnswer(await CallOperationAsync(curl, ["-sS"], "library.yaml", "findBooks", echoServer, []));
        break;
    case "relative-server":
        PrintAnswer(await CallOperationAsync(curl, ["-sS"], "library.yaml", "getBook", null, bookToFind));
        break;
    case "outside-the-root":
        PrintAnswer(await CallOperationAsync(curl, ["-sS"], "../library.yaml", "getBook", echoServer, bookToFind));
        break;
    case "surl-refuses-the-post":
        await CallOnSurlAsync(curl, workingFolder, "addBook", bookToAdd, ["-sS", "-f", "-o", "refused.txt"]);
        break;
    default:
        Console.WriteLine($"unknown case {scenario}");
        return 2;
}

return 0;

// The command line for one operation: the options, the description, the operation id, the
// server (left out when serverUrl is null), then one name=value per parameter.
static async Task<CurlAnswer> CallOperationAsync(
    McpClient curl,
    List<string> options,
    string description,
    string operationId,
    string? serverUrl,
    Dictionary<string, string> parameters)
{
    List<string> commandLine = [.. options, "--openapi", description, "--operation", operationId];
    if (serverUrl is not null)
    {
        commandLine.AddRange(["--openapi-server", serverUrl]);
    }

    commandLine.AddRange(parameters.Select(parameter => $"{parameter.Key}={parameter.Value}"));
    return await RunCurlAsync(curl, commandLine);
}

// A server surl-mcp starts on the folder site; get_exchanges shows the request line that reached it.
static async Task CallOnSurlAsync(
    McpClient curl,
    string workingFolder,
    string operationId,
    Dictionary<string, string> parameters,
    List<string> options)
{
    await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["arguments"] = new[] { "--directory", "site" },
    });
    JsonElement server = started.StructuredContent!.Value;
    string serverId = server.GetProperty("server_id").GetString()!;
    string surlServer = server.GetProperty("bound_urls")[0].GetString()! + "v1";

    PrintAnswer(await CallOperationAsync(curl, options, "library.yaml", operationId, surlServer, parameters));

    string requestLine = await ReadFirstRequestLineAsync(surl, serverId);
    Console.WriteLine($"surl received: {requestLine}");
}

static void PrintAnswer(CurlAnswer answer)
{
    if (answer.ExitCode is null)
    {
        Console.WriteLine($"curl not run, tool error {YesOrNo(answer.IsError)}, failure {answer.FailureKind}");
        Console.WriteLine(answer.FailureText);
        return;
    }

    Console.WriteLine($"exitCode {answer.ExitCode}, tool error {YesOrNo(answer.IsError)}");
    foreach (string outputLine in SplitLines(answer.StandardOutput).DefaultIfEmpty(""))
    {
        Console.WriteLine($"standardOutput: {outputLine}");
    }

    foreach (string errorLine in SplitLines(answer.StandardError))
    {
        Console.WriteLine($"standardError: {errorLine}");
    }
}

static string[] SplitLines(string text) => text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);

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

// curl-mcp's curl tool takes curl's own command line and answers exitCode, standardOutput and
// standardError; a nonzero exit code is a tool error. A call refused before curl runs answers
// no exit code, only failure, with its kind and text.
static async Task<CurlAnswer> RunCurlAsync(McpClient curl, List<string> commandLine)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = commandLine });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    JsonElement root = answer.RootElement;
    JsonElement exitCode = root.GetProperty("exitCode");
    bool hasFailure = root.TryGetProperty("failure", out JsonElement failure) && failure.ValueKind == JsonValueKind.Object;
    return new CurlAnswer(
        exitCode.ValueKind == JsonValueKind.Number ? exitCode.GetInt32() : null,
        ReadStreamText(root, "standardOutput"),
        ReadStreamText(root, "standardError"),
        result.IsError is true,
        hasFailure ? failure.GetProperty("kind").GetString() : null,
        hasFailure ? failure.GetProperty("text").GetString() : null);
}

static string ReadStreamText(JsonElement root, string streamName) =>
    root.TryGetProperty(streamName, out JsonElement stream) && stream.ValueKind == JsonValueKind.Object
        ? stream.GetProperty("content").GetString() ?? ""
        : "";

// The request line of the first exchange the server recorded: get_exchanges, asked again until
// it holds one, since the server's record can trail curl by a moment. At most 10 s.
static async Task<string> ReadFirstRequestLineAsync(McpClient surl, string serverId)
{
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
        JsonElement exchanges = result.StructuredContent!.Value.GetProperty("exchanges");
        if (exchanges.GetArrayLength() > 0)
        {
            string received = exchanges[0].GetProperty("chunks")[0].GetProperty("data").GetString()!;
            return received.Split("\r\n")[0];
        }

        await Task.Delay(100);
    }

    return "(nothing)";
}

static string YesOrNo(bool isTrue) => isTrue ? "yes" : "no";

record CurlAnswer(int? ExitCode, string StandardOutput, string StandardError, bool IsError, string? FailureKind, string? FailureText);
