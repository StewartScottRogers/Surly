// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Fetches a script that a site offers as a shared dictionary, then its next version, which the site
// sends compressed against that dictionary (RFC 9842), through Curl.Api's compression-dictionary
// extension option. Some cases need answers Surl.Api would not send, so the site is
// DictionarySite below, on TcpListener and SslStream. The .NET libraries have no Brotli or
// Zstandard encoder that takes a dictionary, so the site compresses nothing: it sends two streams
// made once from the two scripts, and the comment on each says how. Curl.Api turning them back into
// version 2 is the proof that it used the stored dictionary.
// Run: dotnet run program.cs [-- store | headers | dcz | plain | outside | wrong | surl | http]
//   (no argument) store version 1, then fetch version 2 with the option
//   store         the folder the dictionary was stored in
//   headers       what the client sent on each request
//   dcz           fetch version 2 as dcz, the Zstandard form
//   plain         fetch version 2 without the option
//   outside       fetch /lib.js, which the dictionary's match pattern does not cover
//   wrong         fetch a dcb answer that names a dictionary the client did not offer
//   surl          fetch version 2 from a Surl.Api server, which offers no dictionary
//   http          fetch twice over plain http from a Surl.Api server that offers a dictionary
#:package Surly.Surl.Api@1.0.1
#:package Surly.Curl.Api@1.0.4

using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "";
string dictionaryFolder = Path.GetFullPath("dicts");
var trustTheServerCertificate = new CurlClientOptions
{
    Tls = new CurlTlsOptions { Origin = new CurlTlsPeerOptions { CertificateAuthorityFile = "server.pem" } },
};

if (scenario == "surl")
{
    return await FetchFromSurlAsync();
}

if (scenario == "http")
{
    return await FetchOverPlainHttpAsync();
}

await using DictionarySite site = DictionarySite.Start();
await using CurlClient client = CurlClient.Create(trustTheServerCertificate);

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

// This surl is given no dictionary to offer, so the same option changes nothing: the file arrives whole and
// the response carries no Use-As-Dictionary header.
async Task<int> FetchFromSurlAsync()
{
    string surlDictionaryFolder = Path.GetFullPath("surl-dicts");
    var serverOptions = new SurlServerOptions
    {
        ListenUrls = { "https://127.0.0.1:0" },
        CertificateFile = "server.pem",
        KeyFile = "server.key",
    };
    serverOptions.Files["app.v1.js"] = DictionarySite.VersionOne;
    serverOptions.Files["app.v2.js"] = DictionarySite.VersionTwo;
    await using SurlServer server = await SurlServer.StartAsync(serverOptions);
    await using CurlClient surlClient = CurlClient.Create(trustTheServerCertificate);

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

// This surl offers version 1 as a dictionary over plain http, where Curl.Api takes none.
async Task<int> FetchOverPlainHttpAsync()
{
    string httpDictionaryFolder = Path.GetFullPath("http-dicts");
    var serverOptions = new SurlServerOptions
    {
        ListenUrls = { "http://127.0.0.1:0" },
        CompressionDictionaries = { new SurlCompressionDictionary("/app.v1.js", Match: "/app.*.js", Id: "app") },
    };
    serverOptions.Files["app.v1.js"] = DictionarySite.VersionOne;
    await using SurlServer server = await SurlServer.StartAsync(serverOptions);
    await using CurlClient plainClient = CurlClient.Create();

    for (int fetch = 0; fetch < 2; fetch++)
    {
        var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}app.v1.js")
        {
            ExtensionOptions = [new("compression-dictionary", httpDictionaryFolder)],
        };
        CurlResponse response = await plainClient.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string text = await new StreamReader(body).ReadToEndAsync();
        bool offersDictionary = response.Headers.Any(header => header.Key.Equals("Use-As-Dictionary", StringComparison.OrdinalIgnoreCase));
        Console.WriteLine($"app.v1.js: {(int)response.StatusCode}, {text.Length} bytes, Use-As-Dictionary sent: {offersDictionary}");
    }

    Console.WriteLine($"files in the store folder: {(Directory.Exists(httpDictionaryFolder) ? Directory.GetFiles(httpDictionaryFolder).Length : 0)}");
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

    readonly TcpListener listener = new(IPAddress.Loopback, 0);
    readonly X509Certificate2 certificate = LoadServerCertificate();
    readonly byte[] dictionaryHash = SHA256.HashData(VersionOne);
    readonly Task serving;

    public string BaseUrl { get; }
    public List<string> RequestLog { get; } = [];
    public int LastBytesOnTheWire { get; private set; }

    DictionarySite()
    {
        listener.Start();
        BaseUrl = $"https://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}";
        serving = ServeAsync();
    }

    public static DictionarySite Start() => new();

    // Windows cannot serve with the key as CreateFromPemFile holds it, so it goes through PKCS #12 once.
    static X509Certificate2 LoadServerCertificate()
    {
        using X509Certificate2 fromPem = X509Certificate2.CreateFromPemFile("server.pem", "server.key");
        return X509CertificateLoader.LoadPkcs12(fromPem.Export(X509ContentType.Pkcs12), password: null);
    }

    // One request on each connection, one connection at a time: all that these fetches need.
    async Task ServeAsync()
    {
        while (true)
        {
            TcpClient connection;
            try
            {
                connection = await listener.AcceptTcpClientAsync();
            }
            catch (Exception stopped) when (stopped is SocketException or ObjectDisposedException)
            {
                return;
            }

            using (connection)
            {
                await AnswerAsync(connection);
            }
        }
    }

    async Task AnswerAsync(TcpClient connection)
    {
        await using var stream = new SslStream(connection.GetStream());
        await stream.AuthenticateAsServerAsync(certificate);

        (string pathAndQuery, Dictionary<string, string> requestHeaders) = await ReadRequestHeadAsync(stream);
        string offeredDictionary = requestHeaders.GetValueOrDefault("Available-Dictionary", "-");
        string dictionaryId = requestHeaders.GetValueOrDefault("Dictionary-ID", "-");
        string acceptEncoding = requestHeaders.GetValueOrDefault("Accept-Encoding", "-");
        RequestLog.Add($"GET {pathAndQuery} Available-Dictionary: {offeredDictionary} Dictionary-ID: {dictionaryId} Accept-Encoding: {acceptEncoding}");

        SiteResponse response = ChooseResponse(pathAndQuery, offeredDictionary, acceptEncoding.Split(',', StringSplitOptions.TrimEntries));
        string responseHead = string.Join("\r\n",
        [
            $"HTTP/1.1 {response.Status}",
            "Content-Type: text/javascript",
            $"Content-Length: {response.Body.Length}",
            "Connection: close",
            .. response.Headers,
            "\r\n",
        ]);
        LastBytesOnTheWire = response.Body.Length;
        await stream.WriteAsync((byte[])[.. Encoding.ASCII.GetBytes(responseHead), .. response.Body]);
    }

    static async Task<(string PathAndQuery, Dictionary<string, string> Headers)> ReadRequestHeadAsync(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
        string requestLine = await reader.ReadLineAsync() ?? "";
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        while (await reader.ReadLineAsync() is { Length: > 0 } headerLine)
        {
            string[] nameAndValue = headerLine.Split(':', 2, StringSplitOptions.TrimEntries);
            headers[nameAndValue[0]] = nameAndValue[1];
        }

        string pathAndQuery = requestLine.Split(' ')[1];
        return (pathAndQuery, headers);
    }

    SiteResponse ChooseResponse(string pathAndQuery, string offeredDictionary, string[] acceptedCodings)
    {
        string[] pathThenQuery = pathAndQuery.Split('?', 2);
        string path = pathThenQuery[0];
        string query = pathThenQuery.ElementAtOrDefault(1) ?? "";

        if (path == "/app.v1.js")
        {
            return new SiteResponse("200 OK", VersionOne, "Use-As-Dictionary: match=\"/app.*.js\", id=\"app\"");
        }

        if (path != "/app.v2.js")
        {
            return new SiteResponse("404 Not Found", []);
        }

        const string Vary = "Vary: Accept-Encoding, Available-Dictionary";
        bool namesOurDictionary = offeredDictionary == $":{Convert.ToBase64String(dictionaryHash)}:";
        bool canSendBrotli = namesOurDictionary && acceptedCodings.Contains("dcb");
        bool canSendZstandard = namesOurDictionary && acceptedCodings.Contains("dcz");

        return query switch
        {
            "coding=dcz" when canSendZstandard =>
                new SiteResponse("200 OK", [.. DczMagic, .. dictionaryHash, .. ZstandardStream], "Content-Encoding: dcz", Vary),
            "coding=wrong-hash" when canSendBrotli =>
                new SiteResponse("200 OK", [.. DcbMagic, .. new byte[32], .. BrotliStream], "Content-Encoding: dcb", Vary),
            _ when canSendBrotli =>
                new SiteResponse("200 OK", [.. DcbMagic, .. dictionaryHash, .. BrotliStream], "Content-Encoding: dcb", Vary),
            _ => new SiteResponse("200 OK", VersionTwo, Vary),
        };
    }

    public async ValueTask DisposeAsync()
    {
        listener.Stop();
        await serving;
        certificate.Dispose();
    }

    sealed record SiteResponse(string Status, byte[] Body, params string[] Headers);
}
