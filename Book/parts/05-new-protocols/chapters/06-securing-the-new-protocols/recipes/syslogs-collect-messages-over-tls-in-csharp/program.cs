// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A syslog collector over TLS inside the test, and a client that logs to it.
// Run: dotnet run program.cs -- <case>
//   trusted         the client trusts the collector's certificate
//   untrusted       it does not
//   no-certificate  a collector started without one
#:package Surly.Surl.Api@0.4.0-preview.38
#:package Surly.Curl.Api@0.4.0-preview.34

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

const string ErrorTopic = "syslog/local0/error";
string scenario = args.Length > 0 ? args[0] : "trusted";

// The collector: TLS from the first byte. AllowAnonymous takes messages from clients that have no certificate.
var options = new SurlServerOptions { ListenUrls = { "syslogs://127.0.0.1:0" }, AllowAnonymous = true };
if (scenario != "no-certificate")
{
    options.CertificateFile = "server.pem";
    options.KeyFile = "server.key";
}

try
{
    await using SurlServer server = await SurlServer.StartAsync(options);
    return await SendAndReadBackAsync(server);
}
catch (SurlServerStartException failure)
{
    Console.WriteLine($"the collector did not start: {failure.Message}");
    return 1;
}

async Task<int> SendAndReadBackAsync(SurlServer server)
{
    string? trustedCertificate = scenario == "untrusted" ? null : "server.pem";
    var originTrust = new CurlTlsPeerOptions { CertificateAuthorityFile = trustedCertificate };
    await using CurlClient client = CurlClient.Create(new CurlClientOptions { Tls = new CurlTlsOptions { Origin = originTrust } });
    var message = new CurlRequest(
        HttpMethod.Post,
        $"{server.BoundUrl}?facility=local0&severity=error&app=backup&host=web1&time=2026-12-25T10:00:00Z")
    {
        Body = CurlContent.FromBytes("disk full"u8.ToArray()),
    };
    try
    {
        await client.SendAsync(message, CancellationToken.None);
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"curl error {(int)failure.Code} {failure.Code}");
        SurlLogPage? unexpectedLog = await TryReadLogAsync(server.Messages);
        Console.WriteLine($"{ErrorTopic}: {(unexpectedLog is null ? "no log" : "a log")}");
        return (int)failure.Code;
    }

    SurlLogPage log = await WaitForLogAsync(server.Messages);
    foreach (SurlLogRecord record in log.Records)
    {
        Console.WriteLine($"{ErrorTopic}: {Encoding.UTF8.GetString(record.Payload.Span)}");
    }

    return 0;
}

// Syslog has no reply, so a sent message may not have arrived yet: read until it has, for at most ten seconds.
static async Task<SurlLogPage> WaitForLogAsync(SurlServerMessages messages)
{
    using var patience = new CancellationTokenSource(TimeSpan.FromSeconds(10));
    while (true)
    {
        SurlLogPage? log = await TryReadLogAsync(messages);
        if (log is not null)
        {
            return log;
        }

        await Task.Delay(50, patience.Token);
    }
}

// A topic has a log once a message has reached it.
static async Task<SurlLogPage?> TryReadLogAsync(SurlServerMessages messages)
{
    try
    {
        return await messages.ReadLogAsync(ErrorTopic);
    }
    catch (SurlNotFoundException)
    {
        return null;
    }
}
