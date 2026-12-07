// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent draws up who may read and who may write a share: surl-mcp serves the share team with a
// grant for each of two groups, and the agent tries a read and a write over FTP as each account,
// and as no account, through curl-mcp's curl tool, then prints the table.
// Run: dotnet run who-may-write.cs -- <case>
//   table      every account and no account, a read and a write each (the default)
//   http       the same table over HTTP
//   anonymous  a server with --allow-anonymous: no account, then Ed
//   bare       a grant that names the group without its @
//   codes      the FTP table with the reply code beside each refusal
//   nouploads  the FTP table from a server without --allow-uploads
//   noplain    the FTP table from a server without --allow-plaintext-auth
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string NoAccount = "(none)";

string scenario = args.Length > 0 ? args[0] : "table";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "ftp://127.0.0.1:0", "http://127.0.0.1:0" },
    ["arguments"] = BuildServerArguments(scenario),
});
if (started.IsError == true)
{
    string firstLine = started.Content.OfType<TextContentBlock>().First().Text.Split('\n')[0];
    Console.WriteLine($"start_server: tool error: {firstLine}");
    return 1;
}

JsonElement boundUrls = started.StructuredContent!.Value.GetProperty("bound_urls");
string ftpUrl = boundUrls[0].GetString()!;
string httpUrl = boundUrls[1].GetString()!;

string[] callers = scenario == "anonymous"
    ? [NoAccount, "ed"]
    : ["ed", "erin", "rita", "gus", NoAccount];
string serverUrl = scenario == "http" ? httpUrl : ftpUrl;
bool shouldShowReplyCodes = scenario == "codes";
int readColumnWidth = shouldShowReplyCodes ? 18 : 12;

Console.WriteLine($"{"account",-8} {"read".PadRight(readColumnWidth)} write");
foreach (string caller in callers)
{
    string uploadName = $"from-{caller.Trim('(', ')')}.txt";
    string readResult = await TryAsync(caller, serverUrl + "team/plan.txt", isUpload: false);
    string writeResult = await TryAsync(caller, serverUrl + "team/" + uploadName, isUpload: true);
    Console.WriteLine($"{caller,-8} {readResult.PadRight(readColumnWidth)} {writeResult}");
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

// The share: the folder team under the root, editors may write it, readers may read it. The
// anonymous case shares it read-only on a server that takes every caller unchecked.
static List<string> BuildServerArguments(string scenario)
{
    string share = scenario == "anonymous" ? "team=team;readonly" : "team=team";
    string grant = scenario == "bare" ? "team=editors:rw" : "team=@editors:rw,@readers:r";

    var serverArguments = new List<string>
    {
        "--user", "ed:edpass",
        "--user", "erin:erinpass",
        "--user", "rita:ritapass",
        "--user", "gus:guspass",
        "--group", "editors=ed,erin",
        "--group", "readers=rita",
        "--share", share,
        "--share-access", grant,
    };
    if (scenario != "nouploads")
    {
        serverArguments.Add("--allow-uploads");
    }

    if (scenario != "noplain")
    {
        serverArguments.Add("--allow-plaintext-auth");
    }

    if (scenario == "anonymous")
    {
        serverArguments.Add("--allow-anonymous");
    }

    return serverArguments;
}

// One try through the curl tool: yes when curl exits 0 (and, over HTTP, the status is 2xx), else
// no with what refused it.
async Task<string> TryAsync(string caller, string url, bool isUpload)
{
    var curlArguments = new List<string> { "-s", "-S", "-o", "out.txt", "-w", "%{response_code}" };
    bool hasAccount = caller != NoAccount;
    if (hasAccount)
    {
        curlArguments.AddRange(["-u", $"{caller}:{caller}pass"]);
    }

    if (isUpload)
    {
        curlArguments.AddRange(["-T", "probe.txt"]);
    }

    curlArguments.Add(url);
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    int exitCode = answer.RootElement.GetProperty("exitCode").GetInt32();
    string responseCode = answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString()!;

    bool wasRefusedByCurl = exitCode != 0;
    if (wasRefusedByCurl && shouldShowReplyCodes)
    {
        return $"no (exit {exitCode}, {responseCode})";
    }

    if (wasRefusedByCurl)
    {
        return $"no (exit {exitCode})";
    }

    bool isHttp = url.StartsWith("http");
    bool isSuccessStatus = responseCode.StartsWith('2');
    if (isHttp && !isSuccessStatus)
    {
        return $"no ({responseCode})";
    }

    return "yes";
}
