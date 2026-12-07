// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent serves a two-word glossary over DICT with surl-mcp and looks a word up with curl-mcp's curl tool.
// Run: dotnet run look-up.cs [-- dict-path]   (default d:surly; try m:surl or d:cheerful)
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string dictPath = args.Length > 0 ? args[0] : "d:surly";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

string serverUrl = await StartGlossaryServerAsync(surl);

// curl-mcp: the curl tool runs curl's own command line in-process, and answers in text, as JSON.
var curlArguments = new Dictionary<string, object?> { ["args"] = new[] { "-s", serverUrl + dictPath } };
CallToolResult result = await curl.CallToolAsync("curl", curlArguments);
JsonElement answer = ReadJsonAnswer(result);
string reply = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;

// DICT ends its lines with CR LF; the program prints them with plain new lines.
bool doLinesEndInCrLf = reply.EndsWith("\r\n");
bool isToolError = result.IsError == true;
Console.WriteLine($"exitCode: {answer.GetProperty("exitCode")}");
Console.WriteLine($"lines end in CR LF: {YesOrNo(doLinesEndInCrLf)}");
Console.Write(reply.Replace("\r\n", "\n"));
Console.WriteLine($"tool error: {YesOrNo(isToolError)}");
return isToolError ? 1 : 0;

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

// surl-mcp: a DICT server on a free port. Each file is a headword: its name the word, its text the definition.
static async Task<string> StartGlossaryServerAsync(McpClient surl)
{
    var definitionsByWord = new Dictionary<string, string>
    {
        ["surly"] = "bad-tempered and unfriendly\n",
        ["surl"] = "the server that answers curl\n",
    };
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "dict://127.0.0.1:0" },
        ["files"] = definitionsByWord,
    });
    return started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

static string YesOrNo(bool isTrue) => isTrue ? "yes" : "no";
