// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Fetches a script that a site offers as a shared dictionary, then its next version, which the site
// sends compressed against that dictionary (RFC 9842), through Curl.Api's compression-dictionary
// extension option. Surl.Api sends no Use-As-Dictionary and no dcb or dcz response, so the site is
// DictionarySite below, on System.Net.HttpListener. The .NET libraries have no Brotli or
// Zstandard encoder that takes a dictionary, so the site compresses nothing: it sends two streams
// made once from the two scripts, and the comment on each says how. Curl.Api turning them back into
// version 2 is the proof that it used the stored dictionary.
// Run: dotnet run program.cs [-- store | headers | dcz | plain | outside | wrong | surl]
//   (no argument) store version 1, then fetch version 2 with the option
//   store         the folder the dictionary was stored in
//   headers       what the client sent on each request
//   dcz           fetch version 2 as dcz, the Zstandard form
//   plain         fetch version 2 without the option
//   outside       fetch /lib.js, which the dictionary's match pattern does not cover
//   wrong         fetch a dcb answer that names a dictionary the client did not offer
//   surl          fetch version 2 from a Surl.Api server, which offers no dictionary
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Net;
using System.Security.Cryptography;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "";
string dictionaryFolder = Path.GetFullPath("dicts");

if (scenario == "surl")
{
    return await FetchFromSurlAsync();
}

await using DictionarySite site = DictionarySite.Start();
await using CurlClient client = CurlClient.Create();

try
{
    switch (scenario)
    {
        case "":
            await Fetch("/app.v1.js", withDictionaryFolder: true);
            await Fetch("/app.v2.js", withDictionaryFolder: true);
            break;
        case "store":
            await Fetch("/app.v1.js", withDictionaryFolder: true);
            foreach (string file in Directory.GetFiles(dictionaryFolder).Order())
            {
                Console.WriteLine($"{Path.GetFileName(file)}, {new FileInfo(file).Length} bytes");
            }
            break;
        case "headers":
            await Fetch("/app.v1.js", withDictionaryFolder: true);
            await Fetch("/app.v2.js", withDictionaryFolder: true);
            await Fetch("/app.v1.js", withDictionaryFolder: true);
            site.RequestLog.ForEach(Console.WriteLine);
            break;
        case "dcz":
            await Fetch("/app.v1.js", withDictionaryFolder: true);
            await Fetch("/app.v2.js?coding=dcz", withDictionaryFolder: true);
            break;
        case "plain":
            await Fetch("/app.v2.js", withDictionaryFolder: false);
            site.RequestLog.ForEach(Console.WriteLine);
            break;
        case "outside":
            await Fetch("/app.v1.js", withDictionaryFolder: true);
            await Fetch("/lib.js", withDictionaryFolder: true);
            Console.WriteLine(site.RequestLog.Last());
            break;
        case "wrong":
            await Fetch("/app.v1.js", withDictionaryFolder: true);
            await Fetch("/app.v2.js?coding=wrong-hash", withDictionaryFolder: true);
            break;
    }
}
catch (CurlException failure)
{
    Console.WriteLine($"CurlException {(int)failure.Code} {failure.Code}");
}

return 0;

// Sends one GET to the site. With the dictionary folder, the request carries the compression-dictionary
// extension option, which is `curl --compression-dictionary <folder>`: the same folder serves every
// request, so a dictionary stored by one is offered on the next.
async Task Fetch(string pathAndQuery, bool withDictionaryFolder)
{
    var request = new CurlRequest(HttpMethod.Get, $"{site.BaseUrl}{pathAndQuery}")
    {
        ExtensionOptions = withDictionaryFolder ? [new("compression-dictionary", dictionaryFolder)] : [],
    };

    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string text = await new StreamReader(body).ReadToEndAsync();
    string firstLine = text.Split('\n')[0];
    Console.WriteLine($"{pathAndQuery}: {(int)response.StatusCode}, {text.Length} bytes decoded, " +
                      $"{site.LastBytesOnTheWire} bytes on the wire, first line \"{firstLine}\"");
}

// surl has no dictionary to offer, so the same option changes nothing: the file arrives whole and
// the response carries no Use-As-Dictionary header.
async Task<int> FetchFromSurlAsync()
{
    string surlDictionaryFolder = Path.GetFullPath("surl-dicts");
    var serverOptions = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
    serverOptions.Files["app.v1.js"] = DictionarySite.VersionOne;
    serverOptions.Files["app.v2.js"] = DictionarySite.VersionTwo;
    await using SurlServer server = await SurlServer.StartAsync(serverOptions);
    await using CurlClient surlClient = CurlClient.Create();

    foreach (string name in new[] { "app.v1.js", "app.v2.js" })
    {
        var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{name}")
        {
            ExtensionOptions = [new("compression-dictionary", surlDictionaryFolder)],
        };
        CurlResponse response = await surlClient.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string text = await new StreamReader(body).ReadToEndAsync();
        bool offersDictionary = response.Headers.Any(header => header.Key.Equals("Use-As-Dictionary", StringComparison.OrdinalIgnoreCase));
        Console.WriteLine($"{name}: {(int)response.StatusCode}, {text.Length} bytes, Use-As-Dictionary sent: {offersDictionary}");
    }

    Console.WriteLine($"files in the store folder: {(Directory.Exists(surlDictionaryFolder) ? Directory.GetFiles(surlDictionaryFolder).Length : 0)}");
    return 0;
}

// A site that offers app.v1.js as a dictionary and answers a client that names it with
// app.v2.js compressed against it, as the console recipe's dict-server.py does.
sealed class DictionarySite : IAsyncDisposable
{
    public static readonly byte[] VersionOne = Encoding.UTF8.GetBytes(
        "// app.js, version 1\n" +
        "export function greet(name) {\n" +
        "  return \"Hello, \" + name + \". The server is not pleased to see you.\";\n" +
        "}\n" +
        "export function farewell(name) {\n" +
        "  return \"Goodbye, \" + name + \". Close the door on your way out.\";\n" +
        "}\n" +
        "export const version = 1;\n");

    public static readonly byte[] VersionTwo = Encoding.UTF8.GetBytes(
        Encoding.UTF8.GetString(VersionOne).Replace("version 1", "version 2").Replace("version = 1", "version = 2"));

    // Made once from the two scripts:
    //   brotli -q 11 -D app.v1.js -c app.v2.js                          (Brotli 1.2.0)
    //   compression.zstd.compress(v2, level=19,
    //       zstd_dict=compression.zstd.ZstdDict(v1, is_raw=True))       (Python 3.14)
    static readonly byte[] BrotliStream = Convert.FromBase64String("odgHwC8po7CTmgyzWAGwSuUfOA==");
    static readonly byte[] ZstandardStream = Convert.FromBase64String("KLUv/SD8dQAAKC8yMjsKAgBioOTvmSs=");
    static readonly byte[] DcbMagic = [0xFF, 0x44, 0x43, 0x42];                   // RFC 9842 section 4
    static readonly byte[] DczMagic = [0x5E, 0x2A, 0x4D, 0x18, 0x20, 0x00, 0x00, 0x00]; // RFC 9842 section 5

    readonly HttpListener listener = new();
    readonly Task serving;
    readonly byte[] dictionaryHash = SHA256.HashData(VersionOne);

    public string BaseUrl { get; }
    public List<string> RequestLog { get; } = [];
    public int LastBytesOnTheWire { get; private set; }

    DictionarySite(int port)
    {
        BaseUrl = $"http://127.0.0.1:{port}";
        listener.Prefixes.Add($"{BaseUrl}/");
        listener.Start();
        serving = ServeAsync();
    }

    public static DictionarySite Start()
    {
        var probe = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        int freePort = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        return new DictionarySite(freePort);
    }

    async Task ServeAsync()
    {
        while (listener.IsListening)
        {
            HttpListenerContext context;
            try
            {
                context = await listener.GetContextAsync();
            }
            catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException)
            {
                return;
            }
            Answer(context);
        }
    }

    void Answer(HttpListenerContext context)
    {
        string pathAndQuery = context.Request.Url!.PathAndQuery;
        string path = context.Request.Url.AbsolutePath;
        string query = context.Request.Url.Query;
        string offered = context.Request.Headers["Available-Dictionary"] ?? "-";
        string dictionaryId = context.Request.Headers["Dictionary-ID"] ?? "-";
        string acceptEncoding = context.Request.Headers["Accept-Encoding"] ?? "-";
        string[] acceptedCodings = acceptEncoding.Split(',', StringSplitOptions.TrimEntries);
        RequestLog.Add($"GET {pathAndQuery} Available-Dictionary: {offered} Dictionary-ID: {dictionaryId} Accept-Encoding: {acceptEncoding}");

        HttpListenerResponse response = context.Response;
        response.ContentType = "text/javascript";

        byte[]? body;
        if (path == "/app.v1.js")
        {
            response.Headers["Use-As-Dictionary"] = "match=\"/app.*.js\", id=\"app\"";
            body = VersionOne;
        }
        else if (path == "/app.v2.js")
        {
            response.Headers["Vary"] = "Accept-Encoding, Available-Dictionary";
            bool namesOurDictionary = offered == $":{Convert.ToBase64String(dictionaryHash)}:";
            if (namesOurDictionary && query == "?coding=dcz" && acceptedCodings.Contains("dcz"))
            {
                response.Headers["Content-Encoding"] = "dcz";
                body = [.. DczMagic, .. dictionaryHash, .. ZstandardStream];
            }
            else if (namesOurDictionary && query == "?coding=wrong-hash" && acceptedCodings.Contains("dcb"))
            {
                response.Headers["Content-Encoding"] = "dcb";
                body = [.. DcbMagic, .. new byte[32], .. BrotliStream];
            }
            else if (namesOurDictionary && acceptedCodings.Contains("dcb"))
            {
                response.Headers["Content-Encoding"] = "dcb";
                body = [.. DcbMagic, .. dictionaryHash, .. BrotliStream];
            }
            else
            {
                body = VersionTwo;
            }
        }
        else
        {
            response.StatusCode = 404;
            body = [];
        }

        LastBytesOnTheWire = body.Length;
        response.ContentLength64 = body.Length;
        response.OutputStream.Write(body);
        response.Close();
    }

    public async ValueTask DisposeAsync()
    {
        listener.Stop();
        listener.Close();
        await serving;
    }
}
