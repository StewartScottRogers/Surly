// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent asks a GraphQL API for its schema through curl-mcp's curl tool with --graphql-introspect,
// writes a query for every field the schema gives the type Book, and sends it with --graphql and
// --graphql-variables. The API is gql-server.py on the port given; surl-mcp's start_server shows
// that surl has no GraphQL server.
// Run: dotnet run query-the-api.cs -- <case> <port of gql-server.py>
//   introspect-and-query  read the schema, write the query from it, send it with variables (the solution)
//   what-is-sent          send the query to /echo, which answers with the request it was sent
//   unknown-field         ask for a field Book does not have
//   no-such-book          ask for a book the API does not hold
//   not-an-object         give variables that are not a JSON object
//   outside-the-folder    name a query file outside the folder curl-mcp is confined to
//   surl                  send the query to a server surl-mcp started
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args[0];
int apiPort = int.Parse(args[1]);
string apiUrl = $"http://127.0.0.1:{apiPort}/graphql";
string echoUrl = $"http://127.0.0.1:{apiPort}/echo";

// curl-mcp may read and write only inside this folder, which CURL_MCP_ROOT names.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

const string BookOneVariables = """{"id": "1"}""";

switch (scenario)
{
    case "introspect-and-query":
        await IntrospectAndQueryAsync(curl, apiUrl);
        break;
    case "what-is-sent":
        PrintAnswer(await RunCurlAsync(curl,
            ["-s", "--graphql", "book.graphql", "--graphql-variables", BookOneVariables, "--graphql-operation", "BookById", echoUrl]));
        break;
    case "unknown-field":
        await QueryAndListErrorsAsync(curl, ["-s", "--graphql", "isbn.graphql", "--graphql-variables", BookOneVariables, apiUrl]);
        break;
    case "no-such-book":
        await QueryAndListErrorsAsync(curl, ["-s", "--graphql", "book.graphql", "--graphql-variables", """{"id": "99"}""", apiUrl]);
        break;
    case "not-an-object":
        PrintAnswer(await RunCurlAsync(curl, ["-sS", "--graphql", "book.graphql", "--graphql-variables", """["1"]""", echoUrl]));
        break;
    case "outside-the-folder":
        PrintAnswer(await RunCurlAsync(curl, ["-sS", "--graphql", "../book.graphql", echoUrl]));
        break;
    case "surl":
        await QuerySurlAsync(curl, workingFolder);
        break;
    default:
        Console.WriteLine($"unknown case {scenario}");
        return 2;
}

return 0;

// The solution: the schema first, then a query written from it, then the answer.
static async Task IntrospectAndQueryAsync(McpClient curl, string apiUrl)
{
    CurlAnswer schemaAnswer = await RunCurlAsync(curl, ["-s", "--graphql-introspect", apiUrl]);
    List<string> bookFields = ReadFieldNames(schemaAnswer.StandardOutput, "Book");
    Console.WriteLine($"introspect: exitCode {schemaAnswer.ExitCode}, Book has {string.Join(", ", bookFields)}");

    // The agent writes the query file inside the folder curl-mcp may read.
    string query = $"query BookById($id: ID!) {{\n  book(id: $id) {{\n    {string.Join("\n    ", bookFields)}\n  }}\n}}\n";
    File.WriteAllText("agent-query.graphql", query);

    CurlAnswer bookAnswer = await RunCurlAsync(curl,
        ["-s", "--graphql", "agent-query.graphql", "--graphql-variables", """{"id": "1"}""", apiUrl]);
    PrintAnswer(bookAnswer);
}

// A GraphQL error comes back with status 200 and exit code 0, so the agent reads the answer's
// errors list itself: each message, with the path of the field that failed when there is one.
static async Task QueryAndListErrorsAsync(McpClient curl, List<string> commandLine)
{
    CurlAnswer answer = await RunCurlAsync(curl, commandLine);
    PrintAnswer(answer);
    using JsonDocument graphQlAnswer = JsonDocument.Parse(answer.StandardOutput);
    bool hasErrors = graphQlAnswer.RootElement.TryGetProperty("errors", out JsonElement errors);
    if (!hasErrors)
    {
        Console.WriteLine("GraphQL errors: none");
        return;
    }

    foreach (JsonElement error in errors.EnumerateArray())
    {
        string path = error.TryGetProperty("path", out JsonElement pathElement)
            ? " at path " + string.Join(".", pathElement.EnumerateArray().Select(segment => segment.ToString()))
            : "";
        Console.WriteLine($"GraphQL error: {error.GetProperty("message").GetString()}{path}");
    }
}

// surl answers the POST itself, as a write it refuses; get_exchanges shows what reached it.
static async Task QuerySurlAsync(McpClient curl, string workingFolder)
{
    await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    });
    JsonElement server = started.StructuredContent!.Value;
    string serverId = server.GetProperty("server_id").GetString()!;
    string surlUrl = server.GetProperty("bound_urls")[0].GetString()! + "graphql";

    CurlAnswer answer = await RunCurlAsync(curl,
        ["-sS", "-f", "--graphql", "book.graphql", "--graphql-variables", """{"id": "1"}""", "-o", "refused.txt", surlUrl]);
    PrintAnswer(answer);

    string requestLine = await ReadFirstRequestLineAsync(surl, serverId);
    Console.WriteLine($"surl received: {requestLine}");
}

// The names of the fields the introspection answer gives one type.
static List<string> ReadFieldNames(string introspectionAnswer, string typeName)
{
    using JsonDocument schema = JsonDocument.Parse(introspectionAnswer);
    JsonElement wantedType = schema.RootElement
        .GetProperty("data")
        .GetProperty("__schema")
        .GetProperty("types")
        .EnumerateArray()
        .Single(type => type.GetProperty("name").GetString() == typeName);
    return wantedType
        .GetProperty("fields")
        .EnumerateArray()
        .Select(field => field.GetProperty("name").GetString()!)
        .ToList();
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
    Console.WriteLine($"standardOutput: {answer.StandardOutput.TrimEnd()}");
    foreach (string errorLine in answer.StandardError.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
    {
        Console.WriteLine($"standardError: {errorLine}");
    }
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
