// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent fetches one file from an FTP server four ways with curl-mcp, and reads from surl-mcp
// which data-connection command each way sent, over the official MCP SDK.
// Run: dotnet run choose-mode.cs [-- verbose|other|refused]
//   (no argument) default, --disable-epsv, -P -, -P - --disable-eprt
//   verbose       the same default fetch with -v, to read the commands from the client's side
//   other         active mode naming an address that is not the client's
//   refused       the same fetch from a server that accepts no anonymous login
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "modes";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

bool shouldAllowAnonymous = scenario != "refused";
JsonElement startedServer = await StartServerWithOneFileAsync(surl, shouldAllowAnonymous);
var fetcher = new ModeFetcher(
    surl,
    curl,
    serverId: startedServer.GetProperty("server_id").GetString()!,
    fileUrl: startedServer.GetProperty("bound_urls")[0].GetString()! + "hello.txt",
    shouldShowClientEpsv: scenario == "verbose");

switch (scenario)
{
    case "modes":
        await fetcher.FetchAndReportAsync("default", []);
        await fetcher.FetchAndReportAsync("no EPSV", ["--disable-epsv"]);
        await fetcher.FetchAndReportAsync("active", ["-P", "-"]);
        await fetcher.FetchAndReportAsync("active, no EPRT", ["-P", "-", "--disable-eprt"]);
        break;
    case "verbose":
        await fetcher.FetchAndReportAsync("verbose", ["-v"]);
        break;
    case "other":
        await fetcher.FetchAndReportAsync("other address", ["-P", "192.0.2.1"]);
        break;
    case "refused":
        await fetcher.FetchAndReportAsync("refused", []);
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

// surl-mcp: an FTP server on a free port with one file in memory. --allow-anonymous is surl's option
// of that name, passed as surl's own words; the "refused" run leaves it out.
static async Task<JsonElement> StartServerWithOneFileAsync(McpClient surl, bool shouldAllowAnonymous)
{
    var surlArguments = new List<string>();
    if (shouldAllowAnonymous)
    {
        surlArguments.Add("--allow-anonymous");
    }

    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "ftp://127.0.0.1:0" },
        ["arguments"] = surlArguments,
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });
    return started.StructuredContent!.Value;
}

// One file on one FTP server, fetched by curl-mcp, each exchange read back from surl-mcp in turn.
sealed class ModeFetcher(McpClient surl, McpClient curl, string serverId, string fileUrl, bool shouldShowClientEpsv)
{
    private int lastExchangeId;

    // One curl-mcp call, then the commands the newest exchange of the server holds.
    public async Task FetchAndReportAsync(string label, string[] curlOptions)
    {
        // -s keeps curl's progress meter out of the answer.
        string[] curlArguments = curlOptions
            .Prepend("-s")
            .Append(fileUrl)
            .ToArray();
        CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
        JsonElement answer = ReadJsonAnswer(result);

        JsonElement exchange = await ReadNewestExchangeAsync();
        lastExchangeId = exchange.GetProperty("exchange_id").GetInt32();

        string dataCommands = ListDataCommands(exchange);
        string exitCode = answer.GetProperty("exitCode").GetRawText();
        string fileText = answer.GetProperty("standardOutput").GetProperty("content").GetString()!.TrimEnd();
        Console.WriteLine($"{label}: {dataCommands} -> exit {exitCode}, {fileText}");

        if (shouldShowClientEpsv)
        {
            Console.WriteLine(FindClientEpsvLine(answer));
        }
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

    // The commands that open the data connection, in order, with EPRT and PORT cut to their name.
    private static string ListDataCommands(JsonElement exchange)
    {
        IEnumerable<string> dataCommands = exchange
            .GetProperty("chunks")
            .EnumerateArray()
            .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
            .Select(chunk => chunk.GetProperty("data").GetString()!.Split(' ', '\r')[0])
            .Where(IsDataConnectionCommand);
        return string.Join(" ", dataCommands);
    }

    private static bool IsDataConnectionCommand(string commandName) =>
        commandName is "EPSV" or "PASV" or "EPRT" or "PORT";

    // curl -v writes the commands it sends to standard error, each after "> ".
    private static string FindClientEpsvLine(JsonElement answer)
    {
        string standardError = answer.GetProperty("standardError").GetProperty("content").GetString()!;
        return standardError
            .Split('\n')
            .Select(line => line.TrimEnd('\r'))
            .First(line => line.StartsWith("> EPSV", StringComparison.Ordinal));
    }

    private static JsonElement ReadJsonAnswer(CallToolResult result)
    {
        string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
        return JsonDocument.Parse(answerText).RootElement;
    }
}
