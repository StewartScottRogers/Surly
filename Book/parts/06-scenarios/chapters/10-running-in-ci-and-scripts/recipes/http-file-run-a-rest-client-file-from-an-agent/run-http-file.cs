// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs the team's .http file against a test server: surl-mcp starts the server on a
// free port, the agent writes that port and the token into http-client.env.json, and
// curl-mcp's curl tool runs the file with the environment it names. Over the official MCP SDK.
// Run: dotnet run run-http-file.cs [-- ENVIRONMENT [TOKEN [FILE [CURL OPTION ...]]]]
//   ENVIRONMENT  the --http-env name (ci by default; "none" leaves --http-env out)
//   TOKEN        the token the agent writes into the environment file (t0ken-123 by default)
//   FILE         the .http file (requests.http by default)
//   CURL OPTION  options written before --http-file, such as -f and --fail-early
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string environmentName = args.Length > 0 ? args[0] : "ci";
string token = args.Length > 1 ? args[1] : "t0ken-123";
string httpFile = args.Length > 2 ? args[2] : "requests.http";
string[] optionsBeforeTheFile = args.Skip(3).ToArray();

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The server: a folder per tenant, uploads allowed, and one bearer token.
string boundUrl = await StartTheApiServerAsync();
await WriteTheEnvironmentsAsync(new Uri(boundUrl).Authority, token);

string[] environmentOption = environmentName == "none" ? [] : ["--http-env", environmentName];
string[] curlArguments = ["-sS", .. optionsBeforeTheFile, "--http-file", httpFile, .. environmentOption];
CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
JsonElement answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text).RootElement;

// A path outside CURL_MCP_ROOT is refused before curl runs: no exit code, only the failure.
bool wasRefusedBeforeCurlRan = answer.GetProperty("exitCode").ValueKind == JsonValueKind.Null;
if (wasRefusedBeforeCurlRan)
{
    JsonElement failure = answer.GetProperty("failure");
    Console.WriteLine($"refused: {failure.GetProperty("kind").GetString()}");
    Console.Error.WriteLine(failure.GetProperty("text").GetString());
    return 1;
}

int exitCode = answer.GetProperty("exitCode").GetInt32();
string standardOutput = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
string standardError = answer.GetProperty("standardError").GetProperty("content").GetString()!;
Console.WriteLine($"curl exit {exitCode}");
Console.Write(standardOutput);
Console.Error.Write(standardError);
return exitCode;

async Task<McpClient> StartHostAsync(string command, string rootVariable)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = workingFolder },
    });
    return await McpClient.CreateAsync(transport);
}

// start_server on a free port; answers the URL it bound.
async Task<string> StartTheApiServerAsync()
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0/" },
        ["arguments"] = new[] { "--directory", "api", "--allow-uploads", "--user", ":t0ken-123", "--allow-plaintext-auth" },
    });
    return started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
}

// What the agent learns at run time goes in $shared, which every environment reads; each named
// environment picks a tenant.
async Task WriteTheEnvironmentsAsync(string authority, string bearerToken)
{
    await using FileStream environmentFile = File.Create("http-client.env.json");
    await using var json = new Utf8JsonWriter(environmentFile, new JsonWriterOptions { Indented = true });
    json.WriteStartObject();
    json.WriteStartObject("$shared");
    json.WriteString("authority", authority);
    json.WriteString("token", bearerToken);
    json.WriteEndObject();
    WriteTenant(json, "dev", "demo");
    WriteTenant(json, "ci", "ci");
    json.WriteEndObject();
}

static void WriteTenant(Utf8JsonWriter json, string environment, string tenant)
{
    json.WriteStartObject(environment);
    json.WriteString("tenant", tenant);
    json.WriteEndObject();
}
