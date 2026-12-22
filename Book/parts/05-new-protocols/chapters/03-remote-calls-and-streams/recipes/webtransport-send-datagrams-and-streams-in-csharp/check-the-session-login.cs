// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A WebTransport server that needs a login, hosted with Surl.Api; Curl.Api sends game state as a
// datagram and logs on streams, reads the echoes, and the program reads what surl recorded.
// Run: dotnet run check-the-session-login.cs -- <case>
//   datagram    log in as player1, send the state as one datagram (the default)
//   uni         a log line on a unidirectional stream     bidi    a ping on a bidirectional stream
//   big         100,000 bytes on a unidirectional stream
//   fits        a datagram of 1,099 bytes                 too-big a datagram of 1,100 bytes
//   dgram       an unknown wt= mode
//   none        no login            wrong     a wrong password
//   untrusted   log in, but do not trust the certificate
//   no-cert     host webtransport with no certificate
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "datagram";
bool shouldShowWhatSurlRecorded = scenario is "datagram" or "none" or "wrong" or "untrusted";
bool shouldWaitForTheLogin = scenario is "datagram" or "wrong";

// The server: WebTransport over QUIC on a free UDP port, one account, every exchange recorded.
var options = new SurlServerOptions { ListenUrls = { "webtransport://127.0.0.1:0" }, RecordExchanges = true };
if (scenario != "no-cert")
{
    options.CertificateFile = "server.pem";
    options.KeyFile = "server.key";
}

options.Accounts.Add(new SurlAccount("player1", "secret"));
SurlServer server;
try
{
    server = await SurlServer.StartAsync(options);
}
catch (SurlServerStartException failure)
{
    Console.WriteLine($"start refused: {failure.ExitCode} ({(int)failure.ExitCode})");
    Console.WriteLine(failure.Message);
    return (int)failure.ExitCode;
}

await using (server)
{
    int exitCode = await SendTheGameDataAsync();
    if (!shouldShowWhatSurlRecorded)
    {
        return exitCode;
    }

    await PrintWhatSurlRecordedAsync();
    return exitCode;
}

async Task<int> SendTheGameDataAsync()
{
    await using CurlClient client = CurlClient.Create(new CurlClientOptions
    {
        Tls = TlsOptions(),
        Authentication = LoginOptions(),
    });

    // The ?wt= mode says how the Body goes: one datagram, a unidirectional stream, or (none) a bidirectional one.
    (string modeQuery, byte[] payload) = scenario switch
    {
        "uni" => ("?wt=uni", "level 2 loaded"u8.ToArray()),
        "bidi" => ("", "ping"u8.ToArray()),
        "big" => ("?wt=uni", Random.Shared.GetItems<byte>([0, 1, 2, 255], 100_000)),
        "fits" => ("?wt=datagram", new byte[1099]),
        "too-big" => ("?wt=datagram", new byte[1100]),
        "dgram" => ("?wt=dgram", "x"u8.ToArray()),
        _ => ("?wt=datagram", """{"player":1,"x":3,"y":4}"""u8.ToArray()),
    };

    // Each session is bounded at 10 seconds, so one that never answers fails instead of hanging.
    using var timeLimit = new CancellationTokenSource(TimeSpan.FromSeconds(10));
    try
    {
        var request = new CurlRequest(HttpMethod.Post, $"{server.BoundUrl}game{modeQuery}") { Body = payload };
        CurlResponse response = await client.SendAsync(request, timeLimit.Token);
        await using Stream body = response.Body;
        var echoed = new MemoryStream();
        await body.CopyToAsync(echoed, timeLimit.Token);
        PrintTheEcho(payload, echoed.ToArray());
        return 0;
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"refused: {failure.Code} ({(int)failure.Code}): {failure.Message}");
        return (int)failure.Code;
    }
}

// The untrusted case gives no certificate authority, so server.pem is not trusted.
CurlTlsOptions? TlsOptions()
{
    if (scenario == "untrusted")
    {
        return null;
    }

    ReadOnlyMemory<byte>? certificateAuthority = File.ReadAllBytes("server.pem");
    return new CurlTlsOptions { Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = certificateAuthority } };
}

CurlAuthenticationOptions? LoginOptions() => scenario switch
{
    "none" => null,
    "wrong" => new CurlAuthenticationOptions { UserName = "player1", Password = "guess" },
    _ => new CurlAuthenticationOptions { UserName = "player1", Password = "secret" },
};

// Large payloads are compared, not printed.
void PrintTheEcho(byte[] payload, byte[] echoed)
{
    bool isALargePayload = scenario is "big" or "fits";
    if (isALargePayload)
    {
        bool isTheSame = echoed.AsSpan().SequenceEqual(payload);
        Console.WriteLine($"sent {payload.Length} bytes, echoed {echoed.Length}, the same: {isTheSame}");
        return;
    }

    Console.WriteLine($"echoed: {Encoding.UTF8.GetString(echoed)}");
}

// What surl recorded: the CONNECT it received, its answer, and the login it judged.
async Task PrintWhatSurlRecordedAsync()
{
    var loginQuery = new SurlEventQuery { Kind = SurlEventKind.LoginJudged };
    if (shouldWaitForTheLogin)
    {
        await server.WaitForEventAsync(loginQuery, TimeSpan.FromSeconds(10), CancellationToken.None);
    }

    SurlExchangeRecord? exchange = server.Exchanges.FirstOrDefault();
    if (exchange is not null)
    {
        PrintTheConnectHeaders(exchange);
    }

    IEnumerable<LoginJudgedEvent> logins = server
        .FindEvents(loginQuery)
        .Cast<LoginJudgedEvent>();
    foreach (LoginJudgedEvent login in logins)
    {
        Console.WriteLine($"login: {login.Account}, {login.Mechanism}, accepted {login.IsAccepted}");
    }
}

static void PrintTheConnectHeaders(SurlExchangeRecord exchange)
{
    IEnumerable<SurlExchangeChunk> decodedChunks = exchange.Chunks
        .Where(chunk => chunk.Layer == ExchangeBytesLayer.Decoded);
    foreach (SurlExchangeChunk chunk in decodedChunks)
    {
        string direction = chunk.Direction == SurlExchangeDirection.Received ? "received" : "sent";
        foreach (string line in PseudoHeaderLinesOf(chunk))
        {
            Console.WriteLine($"{direction} {line}");
        }
    }
}

static IEnumerable<string> PseudoHeaderLinesOf(SurlExchangeChunk chunk)
{
    string[] wantedPseudoHeaders = [":method:", ":protocol:", ":path:", ":status:"];
    string headerText = Encoding.ASCII.GetString(chunk.Bytes.Span);
    return headerText
        .Split("\r\n")
        .Where(line => wantedPseudoHeaders.Any(line.StartsWith));
}
