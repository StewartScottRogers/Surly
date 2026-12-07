// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent's side of the conversation, as a C# file-based app: `dotnet run program.cs -- m:ap:*:prefix`.
// It starts surl-mcp and curl-mcp over standard input and output with the official MCP SDK, asks for the
// headwords that match, picks the first, and defines it.
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string question = args[0];

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

string serverUrl = await StartGlossaryServerAsync(surl);

// The question first: the list of matches, or the server's refusal.
string reply = await AskAsync(curl, serverUrl + question);
Console.Write(reply);

// Then the pick: the first word of the list, if there is one, is defined.
Match firstMatch = Regex.Match(reply, "^surl \"(.+)\"$", RegexOptions.Multiline);
if (!firstMatch.Success)
{
    Console.WriteLine("nothing to pick");
    return 0;
}

string pickedWord = firstMatch.Groups[1].Value;
Console.WriteLine($"picked: {pickedWord}");
string definition = await AskAsync(curl, serverUrl + $"d:{pickedWord}");
Console.Write(definition);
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

// surl-mcp: a DICT server on a free port. Each file is a headword: its name the word, its text the definition.
static async Task<string> StartGlossaryServerAsync(McpClient surl)
{
    var definitionsByWord = new Dictionary<string, string>
    {
        ["apple"] = "a round fruit\n",
        ["apricot"] = "a small orange fruit\n",
        ["banana"] = "a long yellow fruit\n",
    };
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "dict://127.0.0.1:0" },
        ["files"] = definitionsByWord,
    });
    return started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
}

// curl-mcp: the curl tool runs curl's own command line in-process and answers in text, as JSON.
// DICT ends its lines with CR LF; they are printed as plain new lines.
static async Task<string> AskAsync(McpClient curl, string url)
{
    var curlArguments = new Dictionary<string, object?> { ["args"] = new[] { "-s", url } };
    CallToolResult result = await curl.CallToolAsync("curl", curlArguments);
    JsonElement answer = ReadJsonAnswer(result);

    string standardOutput = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string replyText = standardOutput.Replace("\r\n", "\n");
    return $"exitCode: {answer.GetProperty("exitCode")}\n{replyText}";
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
