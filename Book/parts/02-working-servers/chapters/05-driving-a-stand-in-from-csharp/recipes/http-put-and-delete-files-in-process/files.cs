// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Puts a file into a running in-process HTTP server and takes it away again, fetching it with a
// client each time. Run: dotnet run files.cs [-- overwrite|folder|events|client-delete|
//   client-delete-loosened|client-delete-allow|nothing|nothing-unchanged|hidden|dot-files]
//   (no argument)  put /reports/a.txt, fetch it, delete it, fetch it again
//   overwrite      put the same path twice
//   folder         list /reports and the root after the put and after the delete
//   events         the store events the put and the delete made
//   client-delete  a client's own DELETE, with no login
//   client-delete-loosened  the same DELETE, on a server with AllowUploads and AllowAnonymous
//   client-delete-allow     the Allow field of that server's answer
//   nothing        delete a file that is not there, and a folder
//   nothing-unchanged       the same two deletes, then list the root and /reports
//   hidden         put a path whose name starts with a dot
//   dot-files      the same put and a GET, on a server with ServeDotFiles
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Text;
using Curl.Api;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "solution";

await using SurlServer server = await SurlServer.StartAsync(CreateServerOptions(scenario));
await using CurlClient client = CurlClient.Create();

switch (scenario)
{
    case "solution":
        await PutFileAsync("reports/a.txt", "quarterly\n");
        await FetchAsync("reports/a.txt");
        await DeleteFileAsync("reports/a.txt");
        await FetchAsync("reports/a.txt");
        break;
    case "overwrite":
        await PutFileAsync("reports/a.txt", "quarterly\n");
        await PutFileAsync("reports/a.txt", "revised\n");
        await FetchAsync("reports/a.txt");
        break;
    case "folder":
        await PutFileAsync("reports/a.txt", "quarterly\n");
        await ListFolderAsync("/");
        await ListFolderAsync("/reports");
        await DeleteFileAsync("reports/a.txt");
        await ListFolderAsync("/");
        await ListFolderAsync("/reports");
        break;
    case "events":
        await PutFileAsync("reports/a.txt", "quarterly\n");
        await DeleteFileAsync("reports/a.txt");
        PrintContentEvents();
        break;
    case "client-delete":
        await ClientDeleteAsync("hello.txt");
        await FetchAsync("hello.txt");
        await DeleteFileAsync("hello.txt");
        await FetchAsync("hello.txt");
        break;
    case "client-delete-loosened":
        await ClientDeleteAsync("hello.txt");
        await FetchAsync("hello.txt");
        break;
    case "client-delete-allow":
        await ClientDeleteAndPrintAllowAsync("hello.txt");
        break;
    case "nothing":
        await PutFileAsync("reports/a.txt", "quarterly\n");
        await DeleteFileAsync("reports/missing.txt");
        await DeleteFileAsync("reports");
        break;
    case "nothing-unchanged":
        await PutFileAsync("reports/a.txt", "quarterly\n");
        await DeleteFileAsync("reports/missing.txt");
        await DeleteFileAsync("reports");
        await ListFolderAsync("/");
        await ListFolderAsync("/reports");
        break;
    case "hidden":
        await PutFileAsync(".env", "secret\n");
        break;
    case "dot-files":
        await PutFileAsync(".env", "secret\n");
        await FetchAsync(".env");
        break;
}

return 0;

static SurlServerOptions CreateServerOptions(string scenario)
{
    bool isLoosened = scenario is "client-delete-loosened" or "client-delete-allow";
    var options = new SurlServerOptions
    {
        ListenUrls = { "http://127.0.0.1:0" },
        RecordExchanges = true,
        ServeDotFiles = scenario == "dot-files",
        AllowUploads = isLoosened,
        AllowAnonymous = isLoosened,
    };
    options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
    return options;
}

// The server's side: put and delete need no login, and go straight to the store. The path starts with a slash.
async Task PutFileAsync(string path, string text)
{
    try
    {
        await server.Files.PutAsync("/" + path, Encoding.UTF8.GetBytes(text));
        Console.WriteLine($"put /{path}: {text.Length} bytes");
    }
    catch (Exception failure)
    {
        Console.WriteLine($"put /{path}: {failure.GetType().Name}: {failure.Message}");
    }
}

async Task DeleteFileAsync(string path)
{
    try
    {
        await server.Files.DeleteAsync("/" + path);
        Console.WriteLine($"delete /{path}: done");
    }
    catch (Exception failure)
    {
        Console.WriteLine($"delete /{path}: {failure.GetType().Name}: {failure.Message}");
    }
}

void PrintContentEvents()
{
    var contentEvents = new SurlEventQuery { Store = StoreKind.Content };
    foreach (SurlEvent serverEvent in server.FindEvents(contentEvents))
    {
        var change = (StoreChangedEvent)serverEvent;
        Console.WriteLine($"event: {change.Change} {change.Name}");
    }
}

// A client's own DELETE, sent with no login.
async Task ClientDeleteAsync(string path)
{
    CurlResponse response = await SendClientDeleteAsync(path);
    Console.WriteLine($"client DELETE {path}: {response.StatusCode}");
}

async Task ClientDeleteAndPrintAllowAsync(string path)
{
    CurlResponse refused = await SendClientDeleteAsync(path);
    IEnumerable<string> allowedMethods = refused.Headers
        .Where(header => header.Key.Equals("Allow", StringComparison.OrdinalIgnoreCase))
        .Select(header => header.Value);
    Console.WriteLine($"client DELETE {path}: {refused.StatusCode}, Allow: {string.Join(", ", allowedMethods)}");
}

async Task<CurlResponse> SendClientDeleteAsync(string path)
{
    var request = new CurlRequest(HttpMethod.Delete, $"{server.BoundUrl}{path}");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    await body.CopyToAsync(Stream.Null);
    return response;
}

// The client's side: a GET, as any client of the server would make it.
async Task FetchAsync(string path)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{path}");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string text = await new StreamReader(body).ReadToEndAsync();

    bool isFound = response.StatusCode == 200;
    string shownText = isFound ? " " + text.TrimEnd() : "";
    Console.WriteLine($"GET {path}: {response.StatusCode}{shownText}");
}

async Task ListFolderAsync(string folder)
{
    try
    {
        SurlFolderPage page = await server.Files.ListAsync(folder);
        string names = string.Join(" ", page.Entries.Select(DisplayName));
        string shownNames = names.Length == 0 ? "(empty)" : names;
        Console.WriteLine($"{folder}: {shownNames}");
    }
    catch (Exception failure)
    {
        Console.WriteLine($"{folder}: {failure.GetType().Name}: {failure.Message}");
    }
}

// A folder is shown with a trailing slash, a file by its name.
static string DisplayName(SurlFolderEntry entry)
{
    return entry.IsFolder ? entry.Name + "/" : entry.Name;
}
