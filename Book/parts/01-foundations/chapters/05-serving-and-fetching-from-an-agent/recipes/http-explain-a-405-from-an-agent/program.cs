// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent's upload is refused; it reads the status and the Allow header and says what would fix it.
// Run: dotnet run program.cs [-- <case>]
//   post        POST with a login to a server that takes no uploads (the default)
//   post-on     POST with a login to a server started with --allow-uploads
//   put-on      PUT with a login to that server, as the explanation says
//   put-off     PUT with a login to the server that takes no uploads
//   no-login    POST with no login to the server that takes no uploads
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "post";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

bool areUploadsAllowed = scenario.EndsWith("-on");
JsonElement server = await StartServerAsync(surl, areUploadsAllowed);
string notesUrl = server.GetProperty("bound_urls")[0].GetString()! + "notes.txt";

string method = scenario.StartsWith("put") ? "PUT" : "POST";
bool shouldLogIn = scenario != "no-login";
List<string> curlArguments = BuildCurlArguments(method, shouldLogIn, notesUrl);
CallToolResult sent = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
JsonElement answer = ReadJsonAnswer(sent);
string output = answer.GetProperty("standardOutput").GetProperty("content").GetString()!.Replace("\r\n", "\n");

string[] headLines = FindFinalHead(output).Split('\n');
string statusLine = headLines[0];
int status = int.Parse(statusLine.Split(' ')[1]);
string? allowedMethods = FindAllowHeader(headLines);
string loginWording = shouldLogIn ? "with" : "without";
string uploadsWording = areUploadsAllowed ? "on" : "off";
Console.WriteLine($"{method} {loginWording} a login, uploads {uploadsWording}: {statusLine[9..]}");
Console.WriteLine($"Allow: {allowedMethods ?? "(none)"}");

string explanation = Explain(status, allowedMethods, method);
Console.WriteLine($"explanation: {explanation}");

bool wasUploaded = status is 201 or 204;
if (!wasUploaded)
{
    return 1;
}

await ShowStoredNotesAsync(surl, server);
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

// The server: one account, and uploads only in the -on cases.
static async Task<JsonElement> StartServerAsync(McpClient surl, bool areUploadsAllowed)
{
    var surlArguments = new List<string> { "--user", "alice:s3cret" };
    if (areUploadsAllowed)
    {
        surlArguments.Add("--allow-uploads");
    }

    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["arguments"] = surlArguments,
    });
    return started.StructuredContent!.Value;
}

// The request, through curl-mcp's curl tool: -D - puts the response heads on standard output.
// --digest -u logs in; curl first sends the request without the login and answers the 401 challenge.
static List<string> BuildCurlArguments(string method, bool shouldLogIn, string notesUrl)
{
    var curlArguments = new List<string> { "-s", "-D", "-", "--max-time", "10" };
    if (shouldLogIn)
    {
        curlArguments.AddRange(["--digest", "-u", "alice:s3cret"]);
    }

    string[] uploadArguments = method == "PUT" ? ["-T", "notes.txt"] : ["-d", "a note"];
    curlArguments.AddRange(uploadArguments);
    curlArguments.Add(notesUrl);
    return curlArguments;
}

// The last head is the final answer (a 401 challenge may come before it). Each refusal's short
// text body follows its head on standard output, so only the parts that start HTTP/ are heads.
static string FindFinalHead(string output) =>
    output
        .Split("\n\n", StringSplitOptions.RemoveEmptyEntries)
        .Last(part => part.StartsWith("HTTP/"));

static string? FindAllowHeader(string[] headLines)
{
    string? allowLine = headLines
        .Skip(1)
        .FirstOrDefault(line => line.StartsWith("Allow:", StringComparison.OrdinalIgnoreCase));
    return allowLine?[6..].Trim();
}

// What the agent makes of it.
static string Explain(int status, string? allowedMethods, string method)
{
    bool doesServerAllowPut = allowedMethods?.Split(", ").Contains("PUT") == true;
    return status switch
    {
        401 => "the server wants a login before it looks at the method: log in and send it again",
        405 when doesServerAllowPut => $"this server takes uploads, but not by {method}: send the file with PUT",
        405 => "this server takes no uploads: it must be started with --allow-uploads, and then the file sent with PUT and a login",
        201 or 204 => "uploaded",
        _ => "not an answer this agent knows",
    };
}

// Read the file back from the server's store, as the agent's check that it landed.
static async Task ShowStoredNotesAsync(McpClient surl, JsonElement server)
{
    CallToolResult read = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = server.GetProperty("server_id").GetString(),
        ["path"] = "/notes.txt",
    });
    Console.Write($"stored: {read.StructuredContent!.Value.GetProperty("text").GetString()}");
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
