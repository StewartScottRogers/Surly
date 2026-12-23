// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test that sends an order through Curl.Api with its SHA-256 digest fields and checks that a
// response whose body does not match its digest is refused (RFC 9530), with the Curl.Api extension
// option content-digest, which is `curl --content-digest`. Surl.Api sends no Content-Digest or
// Repr-Digest with anything it serves and has no setting to add a response header, so the API
// is DigestApi below, on System.Net.HttpListener, as the console recipe's digest-server.py is.
// Run: dotnet run program.cs [-- request|plain|own-field|repr|sha-512|garbled|md5|unchecked|changed|changed-repr|surl]
//   (no argument) post the order with the option and read what the API judged of its fields,
//                 then fetch a report whose Content-Digest does not match, which is refused
//   repr-sha-512  fetch a report whose Repr-Digest is SHA-512
//   request       the digest fields the API received with the order
//   plain         post the order without the option
//   own-field     post it with a wrong Content-Digest of our own
//   repr          fetch a report that carries only a Repr-Digest
//   sha-512       fetch a report whose Content-Digest is SHA-512
//   garbled       fetch a report whose digest field is not a Byte Sequence
//   md5           fetch a report whose digest is in an algorithm curl does not check
//   unchecked     fetch a report with a wrong digest and no option
//   changed       fetch a report whose Content-Digest does not match its body
//   changed-repr  fetch a report whose Repr-Digest does not match its body
//   surl          fetch a file from a Surl.Api server, which sends no digest field
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Net;
using System.Security.Cryptography;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

byte[] order = Encoding.UTF8.GetBytes("{\"order\": 1017, \"item\": \"spare fuse\", \"quantity\": 3}\n");
string scenario = args.Length > 0 ? args[0] : "";

if (scenario == "surl")
{
    return await FetchFromSurlAsync();
}

await using DigestApi api = DigestApi.Start();
await using CurlClient client = CurlClient.Create();

switch (scenario)
{
    case "":
        await PostOrderAsync(withOption: true);
        await GetReportAsync("/report-changed.json", withOption: true);
        break;
    case "request":
        await PostOrderAsync(withOption: true);
        Console.WriteLine(api.LastRequestFields);
        break;
    case "plain":
        await PostOrderAsync(withOption: false);
        break;
    case "own-field":
        await PostOrderAsync(withOption: true, ownContentDigest: "sha-256=:AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=:");
        break;
    case "repr":
        await GetReportAsync("/report-repr.json", withOption: true);
        break;
    case "repr-sha-512":
        await GetReportAsync("/report-repr-sha512.json", withOption: true);
        break;
    case "sha-512":
        await GetReportAsync("/report-sha512.json", withOption: true);
        break;
    case "garbled":
        await GetReportAsync("/report-garbled.json", withOption: true);
        break;
    case "md5":
        await GetReportAsync("/report-md5.json", withOption: true);
        break;
    case "unchecked":
        await GetReportAsync("/report-changed.json", withOption: false);
        break;
    case "changed":
        await GetReportAsync("/report-changed.json", withOption: true);
        break;
    case "changed-repr":
        await GetReportAsync("/report-changed-repr.json", withOption: true);
        break;
    default:
        await GetReportAsync("/report.json", withOption: true);
        break;
}

return 0;

// The option is `curl --content-digest`: a flag, so its value is null.
IReadOnlyList<KeyValuePair<string, string?>> DigestOption(bool withOption) =>
    withOption ? [new("content-digest", null)] : [];

// Sends the order with the option, and prints the API's verdict on each field of the request.
async Task PostOrderAsync(bool withOption, string? ownContentDigest = null)
{
    var request = new CurlRequest(HttpMethod.Post, $"{api.BaseUrl}/orders")
    {
        Body = order,
        Headers = ownContentDigest is null ? [] : [new("Content-Digest", ownContentDigest)],
        ExtensionOptions = DigestOption(withOption),
    };
    await PrintOutcomeAsync(request);
}

// Gets one of the API's reports, which carries the digest field its path stands for.
async Task GetReportAsync(string path, bool withOption)
{
    var request = new CurlRequest(HttpMethod.Get, $"{api.BaseUrl}{path}")
    {
        ExtensionOptions = DigestOption(withOption),
    };
    await PrintOutcomeAsync(request);
}

async Task PrintOutcomeAsync(CurlRequest request)
{
    string stage = "sending the request";
    using var received = new MemoryStream();
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        stage = "reading the body";
        await using Stream body = response.Body;
        await body.CopyToAsync(received);
        Console.WriteLine($"{(int)response.StatusCode}: {Encoding.UTF8.GetString(received.ToArray()).TrimEnd()}");
    }
    catch (CurlException refusal)
    {
        Console.WriteLine($"refused while {stage}: {(int)refusal.Code} {refusal.Code}");
        Console.WriteLine(refusal.Message);
        Console.WriteLine($"bytes read before the refusal: {received.Length}");
    }
}

// surl serves the file as it is: no digest field to check, so the option has nothing to refuse.
async Task<int> FetchFromSurlAsync()
{
    var serverOptions = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
    serverOptions.Files["report.json"] = DigestApi.Report;
    await using SurlServer server = await SurlServer.StartAsync(serverOptions);
    await using CurlClient surlClient = CurlClient.Create();

    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}report.json")
    {
        ExtensionOptions = DigestOption(withOption: true),
    };
    CurlResponse response = await surlClient.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string text = await new StreamReader(body).ReadToEndAsync();
    bool sendsDigest = response.Headers.Any(header =>
        header.Key.Equals("Content-Digest", StringComparison.OrdinalIgnoreCase) ||
        header.Key.Equals("Repr-Digest", StringComparison.OrdinalIgnoreCase));
    Console.WriteLine($"{(int)response.StatusCode}: {text.TrimEnd()}; digest field sent: {sendsDigest}");
    return 0;
}

// An API that sends and checks Digest Fields: GET answers the report with the digest fields its
// path stands for; POST answers one line for each digest field it was sent, with a correct
// Content-Digest of the answer.
sealed class DigestApi : IAsyncDisposable
{
    public static readonly byte[] Report = Encoding.UTF8.GetBytes("{\"status\": \"green\", \"checked\": 42}\n");

    readonly HttpListener listener = new();
    readonly Task serving;
    readonly string good = Sha256Field(Report);
    readonly string wrong = Sha256Field(Encoding.UTF8.GetBytes("a report from yesterday"));

    public string BaseUrl { get; }
    public string LastRequestFields { get; private set; } = "";

    DigestApi(int port)
    {
        BaseUrl = $"http://127.0.0.1:{port}";
        listener.Prefixes.Add($"{BaseUrl}/");
        listener.Start();
        serving = ServeAsync();
    }

    public static DigestApi Start()
    {
        var probe = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        int freePort = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        return new DigestApi(freePort);
    }

    static string Sha256Field(byte[] body) => "sha-256=:" + Convert.ToBase64String(SHA256.HashData(body)) + ":";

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
        HttpListenerResponse response = context.Response;
        response.ContentType = "text/plain";
        byte[] body;

        if (context.Request.HttpMethod == "POST")
        {
            using var received = new MemoryStream();
            context.Request.InputStream.CopyTo(received);
            byte[] sent = received.ToArray();
            body = Encoding.UTF8.GetBytes(
                Verdict("Content-Digest", context.Request.Headers["Content-Digest"], sent) + "\n" +
                Verdict("Repr-Digest", context.Request.Headers["Repr-Digest"], sent) + "\n");
            LastRequestFields = string.Join("\n", new[] { "Want-Content-Digest", "Want-Repr-Digest", "Content-Digest", "Repr-Digest" }
                .Select(name => $"{name}: {context.Request.Headers[name] ?? "not sent"}"));
            response.Headers["Content-Digest"] = Sha256Field(body);
        }
        else
        {
            (string Name, string Value)? field = context.Request.Url!.AbsolutePath switch
            {
                "/report.json" => ("Content-Digest", good),
                "/report-sha512.json" => ("Content-Digest", "sha-512=:" + Convert.ToBase64String(SHA512.HashData(Report)) + ":"),
                "/report-repr.json" => ("Repr-Digest", good),
                "/report-repr-sha512.json" => ("Repr-Digest", "sha-512=:" + Convert.ToBase64String(SHA512.HashData(Report)) + ":"),
                "/report-changed.json" => ("Content-Digest", wrong),
                "/report-changed-repr.json" => ("Repr-Digest", wrong),
                "/report-md5.json" => ("Content-Digest", "md5=:" + Convert.ToBase64String(MD5.HashData("anything at all"u8)) + ":"),
                "/report-garbled.json" => ("Content-Digest", "sha-256=not a byte sequence"),
                _ => null,
            };
            if (field is null)
            {
                response.StatusCode = 404;
                body = [];
            }
            else
            {
                response.Headers[field.Value.Name] = field.Value.Value;
                body = Report;
            }
        }

        response.ContentLength64 = body.Length;
        response.OutputStream.Write(body);
        response.Close();
    }

    string Verdict(string name, string? sent, byte[] body)
    {
        if (sent is null)
        {
            return $"{name}: not sent";
        }
        return sent.Trim() == Sha256Field(body) ? $"{name}: matches" : $"{name}: does not match";
    }

    public async ValueTask DisposeAsync()
    {
        listener.Stop();
        listener.Close();
        await serving;
    }
}
