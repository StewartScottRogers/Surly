// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent's side of the conversation, as a C# file-based app: `dotnet run program.cs -- SCENARIO`.
// It starts surl-mcp and curl-mcp from PATH over standard input and output with the official
// MCP SDK, calls their tools as an agent would, and prints what the recipe's claims check.
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args[0];

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// surl-mcp: two Gopher servers on free ports holding the same tree; only one lists directories.
string listing = await StartServerOverTreeAsync(surl, ["--list-directories"]);
string bare = await StartServerOverTreeAsync(surl, []);
var gopher = new GopherBrowser(curl, [new Uri(listing).Port, new Uri(bare).Port]);

switch (scenario)
{
    case "walk":
        await gopher.WalkToFirstFileAsync(listing);
        break;
    case "folder-menu":
        gopher.PrintMenu(await gopher.FetchAsync(listing, "1/notes"));
        break;
    case "deepest-menu":
        gopher.PrintMenu(await gopher.FetchAsync(listing, "1/notes/archive"));
        break;
    case "file-by-selector":
        Console.Write(await gopher.FetchAsync(listing, "0/notes/archive/2025.txt"));
        break;
    case "trailing-slash":
        string menuWithSlash = await gopher.FetchAsync(listing, "1/notes/");
        string menuWithoutSlash = await gopher.FetchAsync(listing, "1/notes");
        Console.WriteLine(menuWithSlash == menuWithoutSlash);
        break;
    case "type-is-not-checked":
        Console.Write(await gopher.FetchAsync(listing, "1/hello.txt"));
        gopher.PrintMenu(await gopher.FetchAsync(listing, "0/notes/archive"));
        break;
    case "missing-folder":
        gopher.PrintMenu(await gopher.FetchAsync(listing, "1/notes/nope"));
        break;
    case "missing-file":
        gopher.PrintMenu(await gopher.FetchAsync(listing, "0/notes/archive/2026.txt"));
        break;
    case "listing-off-no-walk":
        gopher.PrintMenu(await gopher.FetchAsync(bare, "1"));
        gopher.PrintMenu(await gopher.FetchAsync(bare, "1/notes"));
        break;
    case "listing-off-file-served":
        Console.Write(await gopher.FetchAsync(bare, "0/hello.txt"));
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

// The same tree on every server: a root file, a notes folder and a folder inside it.
static async Task<string> StartServerOverTreeAsync(McpClient surl, string[] surlArguments)
{
    var filesByPath = new Dictionary<string, string>
    {
        ["hello.txt"] = "hello from surl\n",
        ["notes/today.txt"] = "nothing happened\n",
        ["notes/archive/2025.txt"] = "old news\n",
    };
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "gopher://127.0.0.1:0" },
        ["arguments"] = surlArguments,
        ["files"] = filesByPath,
    });
    return started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
}

sealed class GopherBrowser(McpClient curl, int[] serverPorts)
{
    // curl-mcp: one selector in, one answer out. In a Gopher URL the first character after the slash is
    // the item type; it is not sent, and the rest is the selector. Gopher has no status: the body is all.
    public async Task<string> FetchAsync(string serverUrl, string path)
    {
        CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = serverUrl + path });
        string answerText = fetched.Content.OfType<TextContentBlock>().Single().Text;
        using JsonDocument answer = JsonDocument.Parse(answerText);
        return answer.RootElement.GetProperty("body").GetProperty("content").GetString()!;
    }

    // From the root menu, follow the first directory entry of each menu, then fetch a file.
    public async Task WalkToFirstFileAsync(string serverUrl)
    {
        string selector = "";
        string menu = await FetchAsync(serverUrl, $"1{selector}");
        string? subfolderSelector = FindFirstSelector(menu, itemType: '1');
        while (subfolderSelector is not null)
        {
            string shownSelector = selector == "" ? "/" : selector;
            Console.WriteLine($"menu {shownSelector} -> {subfolderSelector}");
            selector = subfolderSelector;
            menu = await FetchAsync(serverUrl, $"1{selector}");
            subfolderSelector = FindFirstSelector(menu, itemType: '1');
        }

        string fileSelector = FindFirstSelector(menu, itemType: '0')
            ?? throw new InvalidOperationException("The deepest menu lists no file.");
        Console.WriteLine($"file {fileSelector}");
        Console.Write(await FetchAsync(serverUrl, $"0{fileSelector}"));
    }

    // A menu is lines of type+name, selector, host, port, tab-separated, ended by a line holding a dot.
    // Print them without the port, which changes on every run.
    public void PrintMenu(string menu)
    {
        foreach (string line in menu.Split("\r\n", StringSplitOptions.RemoveEmptyEntries))
        {
            Console.WriteLine(HidePorts(line));
        }
    }

    private string HidePorts(string menuLine)
    {
        string shownLine = menuLine;
        foreach (int port in serverPorts)
        {
            shownLine = shownLine.Replace($"\t{port}", "\tPORT");
        }

        return shownLine;
    }

    private static string? FindFirstSelector(string menu, char itemType) =>
        menu
            .Split("\r\n")
            .Where(line => line.StartsWith(itemType))
            .Select(line => line.Split('\t')[1])
            .FirstOrDefault();
}
