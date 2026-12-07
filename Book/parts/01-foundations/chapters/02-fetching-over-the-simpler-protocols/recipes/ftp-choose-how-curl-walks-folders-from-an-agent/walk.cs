// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent fetches files three folders down with each --ftp-method through curl-mcp, and reads from
// surl-mcp which path commands each one sent, over the official MCP SDK.
// Run: dotnet run walk.cs [-- default|verbose|locked|missing]
//   (no argument) one file with each of multicwd, singlecwd and nocwd
//   default       a fetch with no --ftp-method
//   verbose       a singlecwd fetch with -v, to read the CWD from the client's side
//   locked        a file under a folder whose CWD the server refuses, with each method
//   missing       a missing file, and a missing folder with multicwd and nocwd
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "methods";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

JsonElement startedServer = await StartServerWithLockedFolderAsync(surl);
var walk = new FolderWalk(
    surl,
    curl,
    serverId: startedServer.GetProperty("server_id").GetString()!,
    serverUrl: startedServer.GetProperty("bound_urls")[0].GetString()!,
    shouldShowClientCwd: scenario == "verbose");

switch (scenario)
{
    case "methods":
        await walk.FetchAndReportAsync("multicwd", ["--ftp-method", "multicwd"], "a/b/c/one.txt");
        await walk.FetchAndReportAsync("singlecwd", ["--ftp-method", "singlecwd"], "d/e/f/two.txt");
        await walk.FetchAndReportAsync("nocwd", ["--ftp-method", "nocwd"], "g/h/i/three.txt");
        break;
    case "default":
        await walk.FetchAndReportAsync("default", [], "a/b/c/one.txt");
        break;
    case "verbose":
        await walk.FetchAndReportAsync("verbose", ["-v", "--ftp-method", "singlecwd"], "d/e/f/two.txt");
        break;
    case "locked":
        string serverReplies = await walk.FetchAndReportAsync("multicwd", ["--ftp-method", "multicwd"], "locked/in/there.txt");
        Console.WriteLine(serverReplies.Split("\r\n").First(line => line.StartsWith("550")));
        await walk.FetchAndReportAsync("singlecwd", ["--ftp-method", "singlecwd"], "locked/in/there.txt");
        await walk.FetchAndReportAsync("nocwd", ["--ftp-method", "nocwd"], "locked/in/there.txt");
        break;
    case "missing":
        await walk.FetchAndReportAsync("missing file", ["--ftp-method", "multicwd"], "a/b/c/nope.txt");
        await walk.FetchAndReportAsync("missing folder, multicwd", ["--ftp-method", "multicwd"], "a/nope/x.txt");
        await walk.FetchAndReportAsync("missing folder, nocwd", ["--ftp-method", "nocwd"], "a/nope/x.txt");
        break;
}

return 0;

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

// surl-mcp: an FTP server with four files, and a fault rule, in surl's own words, that answers 550
// to every CWD under /locked.
static async Task<JsonElement> StartServerWithLockedFolderAsync(McpClient surl)
{
    var filesByPath = new Dictionary<string, string>
    {
        ["a/b/c/one.txt"] = "one\n",
        ["d/e/f/two.txt"] = "two\n",
        ["g/h/i/three.txt"] = "three\n",
        ["locked/in/there.txt"] = "there\n",
    };
    string[] surlArguments =
    [
        "--allow-anonymous",
        "--fault", "error;scheme=ftp;command=CWD;path=/locked;reply=550 CWD is not allowed here",
    ];
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "ftp://127.0.0.1:0" },
        ["arguments"] = surlArguments,
        ["files"] = filesByPath,
    });
    return started.StructuredContent!.Value;
}

// One FTP server, fetched from by curl-mcp, its exchanges read back from surl-mcp one at a time.
sealed class FolderWalk(McpClient surl, McpClient curl, string serverId, string serverUrl, bool shouldShowClientCwd)
{
    private int lastExchangeId;

    // One curl-mcp call, then the path commands the newest exchange of the server holds.
    // Returns everything the server sent in that exchange.
    public async Task<string> FetchAndReportAsync(string label, string[] curlOptions, string path)
    {
        // -s keeps curl's progress meter out of the answer.
        string[] curlArguments = curlOptions
            .Prepend("-s")
            .Append(serverUrl + path)
            .ToArray();
        CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
        JsonElement answer = ReadJsonAnswer(result);

        JsonElement exchange = await ReadNewestExchangeAsync();
        lastExchangeId = exchange.GetProperty("exchange_id").GetInt32();
        List<JsonElement> chunks = exchange.GetProperty("chunks").EnumerateArray().ToList();

        if (shouldShowClientCwd)
        {
            Console.WriteLine(FindClientCwdLine(answer));
        }

        string exitCode = answer.GetProperty("exitCode").GetRawText();
        string fileText = answer.GetProperty("standardOutput").GetProperty("content").GetString()!.TrimEnd();
        Console.WriteLine($"{label}: {ListPathCommands(chunks)} -> exit {exitCode}, {fileText}");
        return JoinSentData(chunks);
    }

    private async Task<JsonElement> ReadNewestExchangeAsync()
    {
        JsonElement recorded = await ReadSettledRecordAsync();
        return recorded
            .GetProperty("exchanges")
            .EnumerateArray()
            .Last();
    }

    // get_exchanges, asked again until the newest exchange ends with a reply and two answers 100 ms apart
    // agree: the server's record can trail curl by a moment. At most 10 s, then the last answer.
    private async Task<JsonElement> ReadSettledRecordAsync()
    {
        JsonElement previousAnswer = default;
        var waited = Stopwatch.StartNew();
        while (waited.Elapsed.TotalSeconds < 10)
        {
            JsonElement answer = await ReadExchangesAfterLastAsync();
            bool hasPreviousAnswer = previousAnswer.ValueKind is not JsonValueKind.Undefined;
            bool isSettled = hasPreviousAnswer && answer.GetRawText() == previousAnswer.GetRawText();
            if (EndsWithReply(answer) && isSettled)
            {
                return answer;
            }

            previousAnswer = answer;
            await Task.Delay(100);
        }

        return previousAnswer;
    }

    private async Task<JsonElement> ReadExchangesAfterLastAsync()
    {
        CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["after_exchange_id"] = lastExchangeId,
        });
        return result.StructuredContent!.Value.Clone();
    }

    // True once the newest exchange ends with something the server sent, as every finished exchange here does.
    private static bool EndsWithReply(JsonElement answer)
    {
        JsonElement newestExchange = answer.GetProperty("exchanges").EnumerateArray().LastOrDefault();
        if (newestExchange.ValueKind is not JsonValueKind.Object)
        {
            return false;
        }

        JsonElement finalChunk = newestExchange.GetProperty("chunks").EnumerateArray().LastOrDefault();
        return finalChunk.ValueKind is JsonValueKind.Object
            && finalChunk.GetProperty("direction").GetString() == "sent";
    }

    // The path commands the server received, in order: CWD with its argument, SIZE and RETR with theirs.
    private static string ListPathCommands(List<JsonElement> chunks)
    {
        IEnumerable<string> pathCommands = chunks
            .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
            .Select(chunk => chunk.GetProperty("data").GetString()!.TrimEnd('\r', '\n'))
            .Where(IsPathCommand);
        return string.Join(", ", pathCommands);
    }

    private static bool IsPathCommand(string line) =>
        line.StartsWith("CWD ") || line.StartsWith("SIZE ") || line.StartsWith("RETR ");

    private static string JoinSentData(List<JsonElement> chunks)
    {
        IEnumerable<string?> sentData = chunks
            .Where(chunk => chunk.GetProperty("direction").GetString() == "sent")
            .Select(chunk => chunk.GetProperty("data").GetString());
        return string.Concat(sentData);
    }

    // curl -v writes the commands it sends to standard error, each after "> ".
    private static string FindClientCwdLine(JsonElement answer)
    {
        string standardError = answer.GetProperty("standardError").GetProperty("content").GetString()!;
        return standardError
            .Split('\n')
            .Select(line => line.TrimEnd('\r'))
            .First(line => line.StartsWith("> CWD", StringComparison.Ordinal));
    }

    private static JsonElement ReadJsonAnswer(CallToolResult result)
    {
        string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
        return JsonDocument.Parse(answerText).RootElement;
    }
}
