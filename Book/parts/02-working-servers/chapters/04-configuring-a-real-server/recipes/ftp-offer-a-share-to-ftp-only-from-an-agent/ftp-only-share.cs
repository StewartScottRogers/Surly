// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts one server that offers a folder as a share to FTP only, with surl-mcp, then tries the share
// over FTP, HTTP and FTPS with curl-mcp and reports which schemes reach it, over the official MCP SDK.
// Run: dotnet run ftp-only-share.cs -- MODE
//   survey         try drop/report.txt over each scheme and report which reach it
//   http           the same path over HTTP, with the status
//   open-http, open-ftp  public/readme.txt, a share with no limit, over each
//   ftps           the FTP-only share over FTPS
//   root           the names an FTP listing of the root holds
//   http-folder    the FTP-only share's folder over HTTP
//   unknown-scheme a protocols= value that names no scheme
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string mode = args.Length > 0 ? args[0] : "survey";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. The shares are folders in it.
string workingFolder = Directory.GetCurrentDirectory();
Directory.CreateDirectory("drop");
Directory.CreateDirectory("public");
File.WriteAllText("drop/report.txt", "totals\n");
File.WriteAllText("public/readme.txt", "open to all\n");

await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// surl-mcp: FTP, HTTP and FTPS listeners on free ports over one served root. --share is surl's own option, in
// surl's own words; --self-signed gives FTPS a throwaway certificate, for a test on your own machine only.
string dropProtocols = mode == "unknown-scheme" ? "nope" : "ftp";
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "ftp://127.0.0.1:0", "http://127.0.0.1:0", "ftps://127.0.0.1:0" },
    ["arguments"] = new[]
    {
        "--allow-anonymous", "--list-directories", "--self-signed",
        "--share", "drop=drop;protocols=" + dropProtocols,
        "--share", "public=public",
    },
});
if (started.IsError == true)
{
    string firstLine = started.Content.OfType<TextContentBlock>().Single().Text.Split('\n')[0];
    Console.WriteLine($"start refused: {firstLine}");
    return 0;
}

JsonElement boundUrls = started.StructuredContent!.Value.GetProperty("bound_urls");
string ftpUrl = boundUrls[0].GetString()!;
string httpUrl = boundUrls[1].GetString()!;
string ftpsUrl = boundUrls[2].GetString()!;

switch (mode)
{
    case "survey":
        await SurveySchemesAsync();
        break;
    case "http":
        Console.WriteLine($"http: {await ReadHttpStatusAsync(httpUrl + "drop/report.txt")}");
        break;
    case "open-http":
        Console.WriteLine($"open-http: {(await FetchAsync(httpUrl + "public/readme.txt")).Text}");
        break;
    case "open-ftp":
        Console.WriteLine($"open-ftp: {(await FetchAsync(ftpUrl + "public/readme.txt")).Text}");
        break;
    case "ftps":
        Console.WriteLine($"ftps: {(await FetchAsync(ftpsUrl + "drop/report.txt")).Text}");
        break;
    case "root":
        Console.WriteLine($"root: {await ListRootNamesAsync()}");
        break;
    case "http-folder":
        Console.WriteLine($"http-folder: {await ReadHttpStatusAsync(httpUrl + "drop/")}");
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

// An agent finds out by trying: a path is reached when curl exits 0, and -f makes HTTP's 404 an exit 22.
async Task SurveySchemesAsync()
{
    (string Scheme, string Url)[] listeners = [("ftp", ftpUrl), ("http", httpUrl), ("ftps", ftpsUrl)];
    var schemesNotReached = new List<string>();
    foreach ((string scheme, string url) in listeners)
    {
        (int exitCode, string text) = await FetchAsync(url + "drop/report.txt");
        bool wasReached = exitCode == 0;
        if (wasReached)
        {
            Console.WriteLine($"{scheme}: reached, {text}");
            continue;
        }

        Console.WriteLine($"{scheme}: exit {exitCode}");
        schemesNotReached.Add(scheme);
    }

    Console.WriteLine($"not reached: {string.Join(", ", schemesNotReached)}");
}

// The FTP listing of the root, its lines joined by spaces.
async Task<string> ListRootNamesAsync()
{
    (_, string listing) = await FetchAsync(ftpUrl, "-l");
    return listing.Replace("\r", "").Replace("\n", " ");
}

// curl-mcp curl: the command line as args. -s keeps the progress meter out, -k accepts the throwaway FTPS
// certificate, -f makes a refusal an exit code. Returns curl's exit code and what it printed.
async Task<(int ExitCode, string Text)> FetchAsync(string url, string extraOption = "-s")
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "-k", "-f", extraOption, url },
    });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    int exitCode = answer.RootElement.GetProperty("exitCode").GetInt32();
    string printed = answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString()!;
    return (exitCode, printed.TrimEnd());
}

// The HTTP status of a fetch: -o to a file and -w for the code, without -f.
async Task<string> ReadHttpStatusAsync(string url)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "-o", "got.txt", "-w", "%{http_code}", url },
    });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    return answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString()!;
}
