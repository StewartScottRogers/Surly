// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Serves a page and the template it shares with its neighbours from a Surl.Api server that offers the
// template as a compression dictionary (RFC 9842), and checks what a client that uses it saves.
// Run: dotnet run program.cs [-- uses | codings | changed | refused | http]
//   (no argument) fetch the dictionary, then the page with it and without it
//   uses          read the server's own record of which answers used the dictionary
//   codings       name the dictionary by hand, taking dcb alone and then dcz alone
//   changed       change the dictionary while the server runs
//   refused       a dictionary path that does not start with a slash
//   http          the same server over plain http, where Curl.Api takes no dictionary
#:package Surly.Surl.Api@1.0.1
#:package Surly.Curl.Api@1.0.3

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Curl.Api;
using Surl.Api;
using Surl.Protocol.Abstractions;

const int CompressedLimit = 200;
const string PageStart = """
    <!DOCTYPE html>
    <html lang="en">
    <head>
      <meta charset="utf-8">
      <title>The Surly Diner</title>
      <link rel="stylesheet" href="/diner.css">
    </head>
    <body>
      <h1>The Surly Diner</h1>

    """;
const string PageEnd = """
      <footer>
        <p>Prices do not include sympathy. The kitchen closes when the cook leaves.</p>
        <p>Complaints are read aloud on Fridays, in the order they were received.</p>
      </footer>
    </body>
    </html>

    """;
const string Template = PageStart + PageEnd;
const string MondayPage = PageStart + "  <p>Soup. It was hot at noon.</p>\n" + PageEnd;

string scenario = args.Length > 0 ? args[0] : "save";
if (scenario == "refused")
{
    await StartWithABadPathAsync();
    return 0;
}

SurlServerOptions diner = ServeTheDiner(dictionaryPath: "/template.html");
if (scenario == "http")
{
    diner.ListenUrls.Clear();
    diner.ListenUrls.Add("http://127.0.0.1:0");
}

await using SurlServer server = await SurlServer.StartAsync(diner);
await using CurlClient client = CurlClient.Create(new CurlClientOptions
{
    Tls = new CurlTlsOptions { Origin = new CurlTlsPeerOptions { CertificateAuthorityFile = "server.pem" } },
});

// The folder Curl.Api keeps dictionaries in, as `curl --compression-dictionary <folder>` does; empty at first.
string dictionaryFolder = Directory.CreateTempSubdirectory("dictionaries-").FullName;
KeyValuePair<string, string?> keepDictionaries = new("compression-dictionary", dictionaryFolder);

switch (scenario)
{
    case "save":
        Console.WriteLine($"dictionary: {Describe(await FetchAsync("template.html", keepDictionaries), Template)}");
        Console.WriteLine($"with it: {DescribePage(await FetchAsync("pages/monday.html", keepDictionaries))}");
        Console.WriteLine($"without it: {DescribePage(await FetchAsync("pages/monday.html"))}");
        break;
    case "uses":
        await FetchAsync("template.html", keepDictionaries);
        await FetchAsync("pages/monday.html", keepDictionaries);
        await PrintDictionaryUsesAsync();
        break;
    case "codings":
        Console.WriteLine($"dcb: {Describe(await FetchNamingTheDictionaryAsync("dcb"), MondayPage)}");
        Console.WriteLine($"dcz: {Describe(await FetchNamingTheDictionaryAsync("dcz"), MondayPage)}");
        break;
    case "changed":
        await FetchAsync("template.html", keepDictionaries);
        await server.Files.PutAsync("/template.html", Encoding.UTF8.GetBytes(Template + "<!-- reprinted -->\n"));
        Console.WriteLine($"old copy: {DescribePage(await FetchAsync("pages/monday.html", keepDictionaries))}");
        await FetchAsync("template.html", keepDictionaries);
        Console.WriteLine($"new copy: {DescribePage(await FetchAsync("pages/monday.html", keepDictionaries))}");
        break;
    case "http":
        await FetchAsync("template.html", keepDictionaries);
        Console.WriteLine($"with it: {DescribePage(await FetchAsync("pages/monday.html", keepDictionaries))}");
        break;
    default:
        throw new ArgumentException($"unknown case {scenario}");
}

Directory.Delete(dictionaryFolder, recursive: true);
return 0;

static SurlServerOptions ServeTheDiner(string dictionaryPath)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "https://127.0.0.1:0" },
        CertificateFile = "server.pem",
        KeyFile = "server.key",
        CompressionDictionaries = { new SurlCompressionDictionary(dictionaryPath, Match: "/pages/*", Id: "diner") },
    };
    options.Files["template.html"] = Encoding.UTF8.GetBytes(Template);
    options.Files["pages/monday.html"] = Encoding.UTF8.GetBytes(MondayPage);
    return options;
}

static async Task StartWithABadPathAsync()
{
    try
    {
        await using SurlServer neverStarted = await SurlServer.StartAsync(ServeTheDiner(dictionaryPath: "template.html"));
    }
    catch (SurlServerStartException refusal)
    {
        Console.WriteLine($"{nameof(SurlServerStartException)}: {refusal.Message.TrimEnd()}");
    }
}

async Task<Answer> FetchAsync(string path, params KeyValuePair<string, string?>[] extensionOptions) =>
    await SendAsync(new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{path}") { ExtensionOptions = extensionOptions! });

// What curl does by itself with a kept dictionary: name it by the SHA-256 hash of its bytes.
// Without the compression-dictionary option Curl.Api hands the body over still compressed.
async Task<Answer> FetchNamingTheDictionaryAsync(string acceptedCoding)
{
    string dictionaryHash = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(Template)));
    return await SendAsync(new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}pages/monday.html")
    {
        Headers = [new("Available-Dictionary", $":{dictionaryHash}:"), new("Accept-Encoding", acceptedCoding)],
    });
}

// Content-Length counts the bytes on the wire; Body is what Curl.Api made of them.
async Task<Answer> SendAsync(CurlRequest request)
{
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    using var body = new StreamReader(response.Body);
    string text = await body.ReadToEndAsync();
    string? contentLength = HeaderOf(response, "Content-Length");
    return new Answer(text, int.Parse(contentLength!), HeaderOf(response, "Content-Encoding"));
}

static string? HeaderOf(CurlResponse response, string name) =>
    response.Headers
        .Where(header => header.Key.Equals(name, StringComparison.OrdinalIgnoreCase))
        .Select(header => header.Value)
        .FirstOrDefault();

static string DescribePage(Answer answer) =>
    $"{Describe(answer, MondayPage)}, page intact {answer.Text == MondayPage}";

static string Describe(Answer answer, string whole)
{
    bool isWhole = answer.BytesOnTheWire == Encoding.UTF8.GetByteCount(whole);
    string size = isWhole ? "whole" : DescribeCompressedSize(answer.BytesOnTheWire);
    return $"{size}, {answer.Coding ?? "no coding"}";
}

static string DescribeCompressedSize(int byteCount) =>
    byteCount < CompressedLimit ? $"under {CompressedLimit} bytes" : $"{byteCount} bytes, too many";

async Task PrintDictionaryUsesAsync()
{
    SurlStoreResult record = await server.RunStoreOperationAsync(new StoreName("compression_dictionaries"), "read_uses");
    foreach (JsonElement use in record.Json.GetProperty("uses").EnumerateArray())
    {
        bool isUnderTheLimit = use.GetProperty("encoded_bytes").GetInt32() < CompressedLimit;
        Console.WriteLine(
            $"{use.GetProperty("path")} used {use.GetProperty("dictionary_path")} as {use.GetProperty("coding")}: " +
            $"{use.GetProperty("original_bytes")} bytes became {(isUnderTheLimit ? "fewer" : "more")} than {CompressedLimit}");
    }
}

record Answer(string Text, int BytesOnTheWire, string? Coding);
