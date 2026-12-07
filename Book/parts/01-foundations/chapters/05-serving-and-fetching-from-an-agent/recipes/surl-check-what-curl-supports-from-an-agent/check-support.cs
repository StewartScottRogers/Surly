// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent asks curl-mcp what this curl supports, checks the answer against curl -V, and asks surl-mcp
// whether it can serve the same schemes, over the official MCP SDK.
// Run: dotnet run check-support.cs [-- version|agree|plan]
//   version       the fields of the version tool's answer (the default)
//   agree         the version tool against curl -V, run through the curl tool
//   plan          for each scheme a plan needs, whether curl speaks it and whether surl serves it
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "version";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// curl-mcp: version takes no arguments and answers in text, as JSON.
CallToolResult versionResult = await curl.CallToolAsync("version", new Dictionary<string, object?>());
JsonElement version = ReadJsonAnswer(versionResult);
string[] protocols = ReadStrings(version, "protocols");
string[] extendedProtocols = ReadStrings(version, "extendedProtocols");
string[] features = ReadStrings(version, "features");

switch (scenario)
{
    case "version":
        PrintVersionFields(version, protocols, extendedProtocols, features);
        break;
    case "agree":
        await CompareWithDashVAsync(curl, version, protocols, features);
        break;
    case "plan":
        await PlanSchemesAsync(surl, protocols, extendedProtocols);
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

static void PrintVersionFields(JsonElement version, string[] protocols, string[] extendedProtocols, string[] features)
{
    Console.WriteLine($"version: {version.GetProperty("version")}");

    string versionLine = version.GetProperty("versionLine").GetString()!;
    string expectedStart = "curl " + version.GetProperty("version").GetString();
    bool doesVersionLineStartRight = versionLine.StartsWith(expectedStart, StringComparison.Ordinal);
    Console.WriteLine($"version line starts: {doesVersionLineStartRight}");

    bool hasProtocols = protocols.Length > 0;
    Console.WriteLine($"protocols: {hasProtocols}, ftp {protocols.Contains("ftp")}, tftp {protocols.Contains("tftp")}, redis {protocols.Contains("redis")}");
    Console.WriteLine($"extended protocols: redis {extendedProtocols.Contains("redis")}, ftp {extendedProtocols.Contains("ftp")}");
    Console.WriteLine($"features: SSL {features.Contains("SSL")}");

    bool isTlsBackendNamed = version.GetProperty("tlsBackend").GetString()!.Length > 0;
    Console.WriteLine($"tls backend named: {isTlsBackendNamed}");
}

// curl -V through the curl tool: the same facts, as the command line prints them.
static async Task CompareWithDashVAsync(McpClient curl, JsonElement version, string[] protocols, string[] features)
{
    var curlArguments = new Dictionary<string, object?> { ["args"] = new[] { "-V" } };
    CallToolResult dashV = await curl.CallToolAsync("curl", curlArguments);
    string standardOutput = ReadJsonAnswer(dashV)
        .GetProperty("standardOutput")
        .GetProperty("content")
        .GetString()!;
    string[] lines = standardOutput
        .Split('\n')
        .Select(line => line.TrimEnd('\r'))
        .ToArray();
    string[] listedProtocols = ReadListLine(lines, "Protocols: ");
    string[] listedFeatures = ReadListLine(lines, "Features: ");

    bool isFirstLineTheVersionLine = lines[0] == version.GetProperty("versionLine").GetString();
    Console.WriteLine($"first line is the version line: {isFirstLineTheVersionLine}");

    bool isEveryProtocolListed = protocols.All(listedProtocols.Contains);
    Console.WriteLine($"every protocol of the tool is in curl -V: {isEveryProtocolListed}");

    bool areFeaturesTheSame = features
        .OrderBy(feature => feature)
        .SequenceEqual(listedFeatures.OrderBy(feature => feature));
    Console.WriteLine($"features are the same: {areFeaturesTheSame}");
}

// The plan: which of these can this agent both serve and fetch?
static async Task PlanSchemesAsync(McpClient surl, string[] protocols, string[] extendedProtocols)
{
    foreach (string scheme in new[] { "http", "ftp", "tftp", "dict", "redis", "carrier-pigeon" })
    {
        bool canCurlFetch = protocols.Contains(scheme) || extendedProtocols.Contains(scheme);
        CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
        {
            ["listen_urls"] = new[] { $"{scheme}://127.0.0.1:0" },
        });
        bool canSurlServe = started.IsError != true;
        Console.WriteLine($"{scheme}: curl {(canCurlFetch ? "yes" : "no")}, surl {(canSurlServe ? "yes" : "no")}");
    }
}

// The words after a label such as "Protocols: " on the first line that starts with it.
static string[] ReadListLine(string[] lines, string label)
{
    string listLine = lines.First(line => line.StartsWith(label, StringComparison.Ordinal));
    return listLine[label.Length..].Split(' ');
}

static string[] ReadStrings(JsonElement version, string propertyName)
{
    return version
        .GetProperty(propertyName)
        .EnumerateArray()
        .Select(element => element.GetString()!)
        .ToArray();
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
