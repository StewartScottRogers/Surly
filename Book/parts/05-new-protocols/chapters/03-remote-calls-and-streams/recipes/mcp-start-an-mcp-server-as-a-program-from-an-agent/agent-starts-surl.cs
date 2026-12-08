// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent's MCP client starts surl itself, as a server program over standard input and output.
// Run: dotnet run agent-starts-surl.cs -- <case>
//   call       start surl, list its tools, call read_file and echo (the default)
//   missing    call read_file for a file that is not there
//   no-login   start surl with an account and no --allow-anonymous, and list its tools
//   write      call write_file without --allow-uploads
//   upload     call write_file with --allow-uploads
//   curl-mcp   let curl-mcp's curl tool start surl from an mcp+stdio URL
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "call";
string workingFolder = Directory.GetCurrentDirectory();

if (scenario == "curl-mcp")
{
    return await LetCurlMcpStartSurlAsync();
}

// The agent's own MCP client starts surl as its server: no port, no surl-mcp.
string[] surlArguments = scenario switch
{
    "no-login" => ["--directory", "site", "--user", "alice:secret", "mcp+stdio:"],
    "upload" => ["--directory", "site", "--allow-uploads", "mcp+stdio:"],
    _ => ["--directory", "site", "mcp+stdio:"],
};
await using McpClient surl = await McpClient.CreateAsync(new StdioClientTransport(new StdioClientTransportOptions
{
    Name = "surl",
    Command = "surl",
    Arguments = surlArguments,
    WorkingDirectory = workingFolder,
}));
Console.WriteLine($"server: {surl.ServerInfo.Name}");

try
{
    return scenario switch
    {
        "no-login" => await ListTheToolsAsync(),
        "missing" => await ReadAMissingFileAsync(),
        "write" or "upload" => await WriteAFileAsync(),
        _ => await ListReadAndEchoAsync(),
    };
}
catch (McpProtocolException failure)
{
    // A call the server cannot run at all is a JSON-RPC error, not a tool result.
    Console.WriteLine($"protocol error {(int)failure.ErrorCode}: {failure.Message}");
    return 1;
}

// curl-mcp runs curl in-process; the mcp+stdio URL makes curl start surl and call the tool.
async Task<int> LetCurlMcpStartSurlAsync()
{
    await using McpClient curl = await McpClient.CreateAsync(new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = "curl-mcp",
        Command = "curl-mcp",
        EnvironmentVariables = new Dictionary<string, string?> { ["CURL_MCP_ROOT"] = workingFolder },
    }));
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[]
        {
            "-s",
            "-d", """{"name":"echo","arguments":{"text":"hello from curl-mcp"}}""",
            "mcp+stdio://localhost/surl?--directory&site&mcp+stdio:",
        },
    });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement curlAnswer = JsonDocument.Parse(answerText).RootElement;
    Console.WriteLine($"exitCode: {curlAnswer.GetProperty("exitCode")}");
    Console.Write(curlAnswer.GetProperty("standardOutput").GetProperty("content").GetString());
    bool didTheToolFail = result.IsError == true;
    return didTheToolFail ? 1 : 0;
}

async Task<int> ListTheToolsAsync()
{
    await PrintTheToolNamesAsync();
    return 0;
}

async Task<int> ReadAMissingFileAsync()
{
    CallToolResult result = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["path"] = "missing.txt",
    });
    Console.WriteLine($"isError: {result.IsError}, text: {TextOf(result)}");
    return 1;
}

async Task<int> WriteAFileAsync()
{
    CallToolResult result = await surl.CallToolAsync("write_file", new Dictionary<string, object?>
    {
        ["path"] = "notes.txt",
        ["text"] = "written over stdio\n",
    });
    Console.WriteLine(TextOf(result));
    return 0;
}

async Task<int> ListReadAndEchoAsync()
{
    await PrintTheToolNamesAsync();
    CallToolResult readResult = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["path"] = "hello.txt",
    });
    Console.Write($"read_file: {TextOf(readResult)}");
    CallToolResult echoResult = await surl.CallToolAsync("echo", new Dictionary<string, object?>
    {
        ["text"] = "hello from the agent",
    });
    Console.WriteLine($"echo: {TextOf(echoResult)}");
    return 0;
}

async Task PrintTheToolNamesAsync()
{
    IList<McpClientTool> tools = await surl.ListToolsAsync();
    IEnumerable<string> toolNames = tools.Select(tool => tool.Name);
    Console.WriteLine("tools: " + string.Join(", ", toolNames));
}

static string TextOf(CallToolResult result)
{
    IEnumerable<string> texts = result.Content
        .OfType<TextContentBlock>()
        .Select(block => block.Text);
    return string.Concat(texts);
}
