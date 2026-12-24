// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts a server that asks for client hints and picks a page by them, fetches the page with
// curl-mcp as different clients would, and reads from surl-mcp which hint decided each answer.
// Run: dotnet run ask-for-hints.cs -- <case>
//   phone        a phone, and curl with its own hints (the solution)
//   asked        ask for a hint curl does not send of its own accord
//   misspelled   a rule that names a file the server does not have
//   refused      a critical hint that is not asked for
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string PhoneHint = "Sec-CH-UA-Mobile: ?1";

string scenario = args.Length > 0 ? args[0] : "phone";
string[] surlArguments = scenario switch
{
    "phone" => ["--accept-ch", "/menu.html=Sec-CH-UA-Mobile", "--vary", "/menu.html=Sec-CH-UA-Mobile:?1=menu-phone.html"],
    "asked" =>
    [
        "--accept-ch", "/menu.html=Sec-CH-UA-Model",
        "--critical-ch", "/menu.html=Sec-CH-UA-Model",
        "--vary", "/menu.html=Sec-CH-UA-Model:*=menu-phone.html",
    ],
    "misspelled" => ["--vary", "/menu.html=Sec-CH-UA-Mobile:?1=menu-phnoe.html"],
    "refused" => ["--critical-ch", "/menu.html=Sec-CH-UA-Model"],
    _ => throw new ArgumentException($"unknown case {scenario}"),
};

// Both hosts may read and write only inside this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["arguments"] = surlArguments,
    ["files"] = new Dictionary<string, string> { ["menu.html"] = "full menu", ["menu-phone.html"] = "short menu" },
});
if (started.IsError is true)
{
    Console.WriteLine($"tool error: {TextOf(started)}");
    return 0;
}

string serverId = started.StructuredContent!.Value.GetProperty("server_id").GetString()!;
string menuUrl = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString() + "menu.html";
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);
long lastSequenceSeen = 0;

switch (scenario)
{
    case "phone":
        await PrintAnswerAsync("a phone", "-H", PhoneHint);
        await PrintAnswerAsync("curl's own hints", "--client-hints");
        break;
    case "asked":
        await PrintAnswerAsync("first request", "--client-hints");
        await PrintAnswerAsync("second request", "--client-hints");
        await PrintAnswerAsync("hint added", "--client-hints", "-H", "Sec-CH-UA-Model: \"Surly 9\"");
        break;
    case "misspelled":
        await PrintAnswerAsync("a phone", "-H", PhoneHint);
        await PrintAnswerAsync("curl's own hints", "--client-hints");
        break;
}

return 0;

// -w adds the status and the hints the server asked for after the page.
async Task PrintAnswerAsync(string sender, params string[] hintOptions)
{
    string[] commandLine = ["-s", .. hintOptions, "-w", " (%{http_code}, asked for [%header{accept-ch}])", menuUrl];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = commandLine });
    using JsonDocument answer = JsonDocument.Parse(TextOf(result));
    string page = answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString()!;
    Console.WriteLine($"{sender}: {page.ReplaceLineEndings("")}; {await DescribeAppliedRuleAsync()}");
}

// One event for each request to a path that has rules, whether one matched or not; asked for by the
// last sequence number seen, so that each request gets its own.
async Task<string> DescribeAppliedRuleAsync()
{
    CallToolResult found = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "client_hint_rule_applied" },
        ["after_sequence"] = lastSequenceSeen,
        ["timeout_ms"] = 20_000,
    });
    JsonElement applied = found.StructuredContent!.Value.GetProperty("event");
    lastSequenceSeen = applied.GetProperty("sequence").GetInt64();
    bool hasMatched = applied.GetProperty("rule_number").GetInt32() > 0;
    return hasMatched ? $"{applied.GetProperty("field")} is {applied.GetProperty("value")}" : "no rule matched";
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

static string TextOf(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;
