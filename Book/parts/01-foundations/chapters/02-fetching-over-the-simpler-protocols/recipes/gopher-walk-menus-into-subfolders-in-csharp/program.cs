// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# file-based app: `dotnet run program.cs -- SCENARIO`. Package versions are the book's pins in
// Book/build/packages.yml; build/pin.py rewrites these lines, and lint checks they match.
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using Curl.Api;
using Surl.Api;

string scenario = args[0];

// Two servers in this process, on free ports: one lists directories, one does not.
await using SurlServer listingServer = await SurlServer.StartAsync(CreateServerOverTree(shouldListDirectories: true));
await using SurlServer bareServer = await SurlServer.StartAsync(CreateServerOverTree(shouldListDirectories: false));
await using CurlClient client = CurlClient.Create();
var gopher = new GopherBrowser(client, [listingServer.BoundUrl.Port, bareServer.BoundUrl.Port]);

Uri listing = listingServer.BoundUrl;
Uri bare = bareServer.BoundUrl;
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

// Files holds the same tree for both servers: a root file, a notes folder and a folder inside it.
static SurlServerOptions CreateServerOverTree(bool shouldListDirectories)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "gopher://127.0.0.1:0" },
        ListDirectories = shouldListDirectories,
    };
    options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
    options.Files["notes/today.txt"] = "nothing happened\n"u8.ToArray();
    options.Files["notes/archive/2025.txt"] = "old news\n"u8.ToArray();
    return options;
}

sealed class GopherBrowser(CurlClient client, int[] serverPorts)
{
    // One selector in, one answer out. In a Gopher URL the first character after the slash is the
    // item type; it is not sent, and the rest is the selector.
    public async Task<string> FetchAsync(Uri serverUrl, string path)
    {
        var request = new CurlRequest(HttpMethod.Get, $"{serverUrl}{path}");
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        var reader = new StreamReader(body);
        return await reader.ReadToEndAsync();
    }

    // From the root menu, follow the first directory entry of each menu, then fetch a file.
    public async Task WalkToFirstFileAsync(Uri serverUrl)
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
