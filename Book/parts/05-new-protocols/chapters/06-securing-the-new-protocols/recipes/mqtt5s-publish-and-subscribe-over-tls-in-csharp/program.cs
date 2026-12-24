// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Publishes and subscribes over mqtt5s:// on an in-process TLS broker with Surl.Api, as a client with Curl.Api.
// Run: dotnet run program.cs [-- case]
//   (no argument)  a message is published over mqtt5s:// and read back over mqtt5s://
//   later          the same message is read twice, by two clients
//   untrusted      the client trusts no certificate authority
//   wrong-name     the broker is reached as localhost
//   insecure       the client skips the certificate check
//   plain          a plain mqtt5:// client reaches the TLS port
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Tls;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "solution";
const string Topic = "devices/boiler/temp";

await using SurlServer server = await SurlServer.StartAsync(CreateBrokerOptions());
string brokerUrl = server.BoundUrl.ToString();

await using CurlClient client = CurlClient.Create(CreateClientOptions());

try
{
    switch (scenario)
    {
        case "later":
            await PublishAsync(brokerUrl, Topic, "71");
            await SubscribeAsync("first", brokerUrl, Topic);
            await SubscribeAsync("second", brokerUrl, Topic);
            break;
        case "wrong-name":
            await SubscribeAsync("client", brokerUrl.Replace("127.0.0.1", "localhost"), Topic);
            break;
        case "plain":
            await SubscribeAsync("client", brokerUrl.Replace("mqtt5s://", "mqtt5://"), Topic);
            break;
        default:
            await PublishAsync(brokerUrl, Topic, "71");
            await SubscribeAsync("subscriber", brokerUrl, Topic);
            break;
    }
}
catch (CurlException refused)
{
    Console.WriteLine($"refused: curl code {(int)refused.Code} {refused.Code}");
    return (int)refused.Code;
}

return 0;

SurlServerOptions CreateBrokerOptions()
{
    return new SurlServerOptions
    {
        ListenUrls = { "mqtt5s://127.0.0.1:0" },
        CertificateFile = "server.pem",
        KeyFile = "server.key",
        AllowAnonymous = true,
        Topics = { "devices/#;retain" },
        AdditionalArguments = { "--mqtt5-disconnect-after-retained" },
    };
}

CurlClientOptions CreateClientOptions()
{
    var tlsOptions = new CurlTlsOptions
    {
        Origin = new CurlTlsPeerOptions
        {
            CertificateAuthorityFile = scenario == "untrusted" ? null : "server.pem",
            VerifyPeer = scenario != "insecure",
        },
    };
    return new CurlClientOptions { Tls = tlsOptions };
}

async Task PublishAsync(string url, string topic, string payload)
{
    var request = new CurlRequest(HttpMethod.Post, url + topic)
    {
        Body = CurlContent.FromBytes(Encoding.UTF8.GetBytes(payload)),
    };
    await client.SendAsync(request, CancellationToken.None);
}

async Task SubscribeAsync(string clientName, string url, string topic)
{
    CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, url + topic), CancellationToken.None);
    await using Stream body = response.Body;
    using var bytes = new MemoryStream();
    await body.CopyToAsync(bytes);
    Console.WriteLine($"{clientName} reads {Encoding.UTF8.GetString(bytes.ToArray())}");
}
