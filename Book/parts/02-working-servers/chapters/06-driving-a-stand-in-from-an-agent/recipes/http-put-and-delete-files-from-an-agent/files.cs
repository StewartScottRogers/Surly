// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent puts and deletes files on a running surl server through surl-mcp, and fetches them
// with curl through curl-mcp after each change. Run: dotnet run files.cs -- <case>
//   solution              put /reports/a.txt, fetch it, delete it, fetch it again
//   read-back             read_file and list_files after a put
//   overwrite             a second put_file on the same path
//   bytes-as-base64       bytes that are not text, put and read as base64
//   text-or-base64        put_file with neither text nor base64
//   client-needs-a-login  a client's DELETE, then delete_file, on hello.txt
//   nothing-to-delete     delete_file on a missing file and on a folder
//   hidden-refused        put_file on /.env
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "solution";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

StandIn server = await StartStandInAsync(surl, curl);

switch (scenario)
{
    case "solution":
        await PutFetchDeleteFetchAsync(server);
        break;
    case "read-back":
        await PutAndReadBackAsync(server);
        break;
    case "overwrite":
        await PutTwiceAsync(server);
        break;
    case "bytes-as-base64":
        await PutAndReadBase64Async(server);
        break;
    case "text-or-base64":
        await PutFileAsync(server, "/empty.txt", null, null);
        break;
    case "client-needs-a-login":
        await DeleteAsClientThenAsAgentAsync(server);
        break;
    case "nothing-to-delete":
        await DeleteWhatIsNotAFileAsync(server);
        break;
    case "hidden-refused":
        await PutFileAsync(server, "/.env", "text", "SECRET=1\n");
        break;
    default:
        Console.Error.WriteLine($"unknown case {scenario}");
        return 2;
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

// A plain HTTP server on a free port, holding one file in memory.
static async Task<StandIn> StartStandInAsync(McpClient surl, McpClient curl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });
    JsonElement answer = started.StructuredContent!.Value;
    string serverId = answer.GetProperty("server_id").GetString()!;
    string serverUrl = answer.GetProperty("bound_urls")[0].GetString()!;
    return new StandIn(surl, curl, serverId, serverUrl);
}

static async Task PutFetchDeleteFetchAsync(StandIn server)
{
    await PutFileAsync(server, "/reports/a.txt", "text", "quarterly\n");
    await FetchAsync(server, "reports/a.txt");
    await DeleteFileAsync(server, "/reports/a.txt");
    await FetchAsync(server, "reports/a.txt");
}

static async Task PutAndReadBackAsync(StandIn server)
{
    await PutFileAsync(server, "/reports/a.txt", "text", "quarterly\n");
    await ReadFileAsync(server, "/reports/a.txt");
    CallToolResult listed = await server.Surl.CallToolAsync("list_files", new Dictionary<string, object?>
    {
        ["server_id"] = server.ServerId,
        ["path"] = "/",
    });
    Report("list_files /", listed);
}

static async Task PutTwiceAsync(StandIn server)
{
    await PutFileAsync(server, "/reports/a.txt", "text", "quarterly\n");
    await PutFileAsync(server, "/reports/a.txt", "text", "revised\n");
    await FetchAsync(server, "reports/a.txt");
}

static async Task PutAndReadBase64Async(StandIn server)
{
    await PutFileAsync(server, "/data.bin", "base64", "AAEC/w==");
    await ReadFileAsync(server, "/data.bin");
}

static async Task DeleteAsClientThenAsAgentAsync(StandIn server)
{
    await DeleteAsClientAsync(server, "hello.txt");
    await FetchAsync(server, "hello.txt");
    await DeleteFileAsync(server, "/hello.txt");
    await FetchAsync(server, "hello.txt");
}

static async Task DeleteWhatIsNotAFileAsync(StandIn server)
{
    await PutFileAsync(server, "/reports/a.txt", "text", "quarterly\n");
    await DeleteFileAsync(server, "/reports/missing.txt");
    await DeleteFileAsync(server, "/reports");
}

// -X DELETE sends a DELETE; -w "%{http_code}" prints the status.
static async Task DeleteAsClientAsync(StandIn server, string path)
{
    CallToolResult deleted = await server.Curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "-X", "DELETE", "-w", "%{http_code}", server.Url + path },
    });
    string answerText = deleted.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    int exitCode = answer.RootElement.GetProperty("exitCode").GetInt32();
    string? output = answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString();
    Console.WriteLine($"curl -X DELETE {path}: exit {exitCode}, " + output);
}

// put_file takes the content as text or as base64; it answers the path and its byte count.
static async Task PutFileAsync(StandIn server, string path, string? contentKind, string? content)
{
    var arguments = new Dictionary<string, object?> { ["server_id"] = server.ServerId, ["path"] = path };
    if (contentKind is not null)
    {
        arguments[contentKind] = content;
    }

    CallToolResult result = await server.Surl.CallToolAsync("put_file", arguments);
    Report("put_file " + path, result);
}

static async Task DeleteFileAsync(StandIn server, string path)
{
    CallToolResult result = await server.Surl.CallToolAsync("delete_file", new Dictionary<string, object?>
    {
        ["server_id"] = server.ServerId,
        ["path"] = path,
    });
    Report("delete_file " + path, result);
}

static async Task ReadFileAsync(StandIn server, string path)
{
    CallToolResult result = await server.Surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = server.ServerId,
        ["path"] = path,
    });
    Report("read_file " + path, result);
}

// surl-mcp answers in structured content, printed here as JSON; a tool error is text that says why.
static void Report(string call, CallToolResult result)
{
    if (result.IsError == true)
    {
        string reason = result.Content.OfType<TextContentBlock>().Single().Text;
        Console.WriteLine($"{call}: error: {reason}");
        return;
    }

    Console.WriteLine($"{call}: {result.StructuredContent!.Value.GetRawText()}");
}

// transfer is curl-mcp's plain fetch; it answers the status and the body, in text, as JSON.
static async Task FetchAsync(StandIn server, string path)
{
    CallToolResult result = await server.Curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = server.Url + path });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    int status = answer.RootElement.GetProperty("statusCode").GetInt32();
    string body = status == 200 ? " " + BodyText(answer.RootElement) : "";
    Console.WriteLine($"transfer {path}: {status}{body}");
}

static string BodyText(JsonElement answer) => answer.GetProperty("body").GetProperty("content").GetString()!.TrimEnd('\n');

record StandIn(McpClient Surl, McpClient Curl, string ServerId, string Url);
