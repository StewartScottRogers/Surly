// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test reads a folder of hundreds of files straight from an in-process server's store, one page
// at a time, with Files.ListAsync, afterName and HasMore. No client and no HTTP.
// Run: dotnet run program.cs [-- <case>]
//   (none)    250 files in pages of 100
//   exact     200 files in pages of 100
//   order     names that differ in case
//   folders   a folder with files and a subfolder
//   cursor    files added while paging
//   limits    limits outside 1 to 1000, and a folder that is not there
#:package Surly.Surl.Api@0.4.0-preview.29

using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "pages";

var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
SeedFiles(options, scenario);
await using SurlServer server = await SurlServer.StartAsync(options);

switch (scenario)
{
    case "pages":
    case "exact":
        await PageThroughLogsAsync();
        break;
    case "order":
        await PrintMixedNamesAsync();
        break;
    case "folders":
        await PrintSiteEntriesAsync();
        break;
    case "cursor":
        await PageWhileFilesArriveAsync();
        break;
    case "limits":
        await TryLimitsAndMissingFolderAsync();
        break;
}

return 0;

static void SeedFiles(SurlServerOptions options, string scenario)
{
    switch (scenario)
    {
        case "pages":
            SeedLogFiles(options, 250);
            break;
        case "exact":
            SeedLogFiles(options, 200);
            break;
        case "order":
            SeedMixedFiles(options, ["b.txt", "B.txt", "a.txt", "A.txt", "10.txt", "2.txt"]);
            break;
        case "folders":
            options.Files["site/index.html"] = "<p>hi</p>\n"u8.ToArray();
            options.Files["site/css/site.css"] = "p{}\n"u8.ToArray();
            options.Files["site/about.html"] = "<p>about</p>\n"u8.ToArray();
            break;
        case "limits":
            options.Files["a.txt"] = "x\n"u8.ToArray();
            break;
        case "cursor":
            SeedMixedFiles(options, ["b.txt", "d.txt", "f.txt", "h.txt"]);
            break;
    }
}

static void SeedLogFiles(SurlServerOptions options, int fileCount)
{
    for (int logNumber = 1; logNumber <= fileCount; logNumber++)
    {
        options.Files[$"logs/log-{logNumber:000}.txt"] = "x\n"u8.ToArray();
    }
}

static void SeedMixedFiles(SurlServerOptions options, string[] names)
{
    foreach (string name in names)
    {
        options.Files[$"mixed/{name}"] = "x\n"u8.ToArray();
    }
}

// The paging loop a test reuses: ask again with the last name seen until HasMore is false.
async Task PageThroughLogsAsync()
{
    var names = new List<string>();
    string? afterName = null;
    int pageNumber = 0;
    bool hasMore = true;
    while (hasMore)
    {
        SurlFolderPage page = await server.Files.ListAsync("/logs", afterName, 100);
        pageNumber++;
        string firstName = page.Entries[0].Name;
        string lastName = page.Entries[^1].Name;
        Console.WriteLine($"page {pageNumber}: {page.Entries.Count} entries, {firstName} to {lastName}, more: {page.HasMore}");
        names.AddRange(page.Entries.Select(entry => entry.Name));

        hasMore = page.HasMore;
        afterName = lastName;
    }

    int differentNameCount = names.Distinct().Count();
    bool isInOrdinalOrder = names.SequenceEqual(names.Order(StringComparer.Ordinal));
    Console.WriteLine($"{names.Count} names, {differentNameCount} different, in order: {isInOrdinalOrder}");
}

async Task PrintMixedNamesAsync()
{
    SurlFolderPage page = await server.Files.ListAsync("/mixed", null, 100);
    Console.WriteLine(JoinNames(page));
}

async Task PrintSiteEntriesAsync()
{
    SurlFolderPage page = await server.Files.ListAsync("/site", null, 100);
    foreach (SurlFolderEntry entry in page.Entries)
    {
        string description = entry.IsFolder ? "folder" : $"file, {entry.ByteCount} bytes";
        Console.WriteLine($"{entry.Name}: {description}");
    }
}

async Task PageWhileFilesArriveAsync()
{
    SurlFolderPage firstPage = await server.Files.ListAsync("/mixed", null, 2);
    Console.WriteLine($"first: {JoinNames(firstPage)}, more: {firstPage.HasMore}");

    // Files arrive between the pages: one before the cursor, one after it.
    await server.Files.PutAsync("/mixed/a.txt", "x\n"u8.ToArray());
    await server.Files.PutAsync("/mixed/e.txt", "x\n"u8.ToArray());

    string lastNameSeen = firstPage.Entries[^1].Name;
    SurlFolderPage secondPage = await server.Files.ListAsync("/mixed", lastNameSeen, 100);
    Console.WriteLine($"second: {JoinNames(secondPage)}, more: {secondPage.HasMore}");
}

async Task TryLimitsAndMissingFolderAsync()
{
    foreach (int limit in new[] { 0, 1001 })
    {
        await TryLimitAsync(limit);
    }

    SurlFolderPage biggestPage = await server.Files.ListAsync("/", null, 1000);
    Console.WriteLine($"limit 1000: {biggestPage.Entries.Count} entries");

    try
    {
        await server.Files.ListAsync("/nowhere", null, 100);
    }
    catch (SurlNotFoundException failure)
    {
        Console.WriteLine($"/nowhere: {failure.GetType().Name}, {failure.Message}");
    }
}

async Task TryLimitAsync(int limit)
{
    try
    {
        await server.Files.ListAsync("/", null, limit);
        Console.WriteLine($"limit {limit}: listed");
    }
    catch (SurlReadRefusedException failure)
    {
        Console.WriteLine($"limit {limit}: {failure.Message}");
    }
}

static string JoinNames(SurlFolderPage page)
{
    IEnumerable<string> names = page.Entries.Select(entry => entry.Name);
    return string.Join(" ", names);
}
