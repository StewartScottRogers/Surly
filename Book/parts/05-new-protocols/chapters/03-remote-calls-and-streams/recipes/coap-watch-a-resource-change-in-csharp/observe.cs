// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of a gateway that observes a CoAP resource: an in-process Surl server holds thermostat.txt, the
// gateway registers as an observer (RFC 7641) over a UdpClient, the file is replaced with Curl.Api, and the
// test prints what the gateway was sent.
// Run: dotnet run observe.cs [-- <case>]
//   coap          replace the file with a CoAP PUT (the default)
//   http          replace it with an HTTP PUT
//   delete        delete it with a CoAP DELETE
//   no-uploads    the same CoAP PUT to a server without AllowUploads
//   no-anonymous  the same CoAP PUT to a server without AllowAnonymous
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Net.Sockets;
using System.Text;
using Curl.Api;
using Surl.Api;

const int ObserveOption = 6;
const int MaxAgeOption = 14;
const byte PayloadMarker = 0xFF;

string changeMethod = args.Length > 0 ? args[0] : "coap";

// CoAP and HTTP on free ports over one in-memory store; AllowUploads and AllowAnonymous let a client with no
// login write.
var options = new SurlServerOptions
{
    ListenUrls = { "coap://127.0.0.1:0", "http://127.0.0.1:0" },
    AllowAnonymous = changeMethod != "no-anonymous",
    AllowUploads = changeMethod != "no-uploads",
};
options.Files["thermostat.txt"] = "setpoint=68"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
Uri coapUrl = server.BoundUrls[0];
Uri httpUrl = server.BoundUrls[1];

// The gateway registers: a confirmable GET with token 7A, Observe 0 (option 6) and Uri-Path thermostat.txt (option 11).
using var gateway = new UdpClient(coapUrl.Host, coapUrl.Port);
byte[] registration = [0x41, 0x01, 0x00, 0x01, 0x7A, 0x60, 0x5D, 0x01, .. "thermostat.txt"u8];
await gateway.SendAsync(registration);
Console.WriteLine($"registered: {await ReceiveTheNextMessageAsync()}");

// The file is replaced, or deleted, by another client.
await using CurlClient client = CurlClient.Create();
CurlRequest change = BuildTheChange();
CurlResponse changed = await client.SendAsync(change, CancellationToken.None);
await changed.Body.DisposeAsync();
Console.WriteLine($"{change.Method} answered {DescribeTheAnswer(changed)}");

// The test's assertion: the gateway is sent the change within 5 seconds.
Console.WriteLine($"then: {await ReceiveTheNextMessageAsync()}");
return 0;

CurlRequest BuildTheChange()
{
    byte[] newSetting = "setpoint=70"u8.ToArray();
    return changeMethod switch
    {
        "http" => new CurlRequest(HttpMethod.Put, $"{httpUrl}thermostat.txt") { Body = CurlContent.FromBytes(newSetting) },
        "delete" => new CurlRequest(HttpMethod.Delete, $"{coapUrl}thermostat.txt"),
        _ => new CurlRequest(HttpMethod.Put, $"{coapUrl}thermostat.txt") { Body = CurlContent.FromBytes(newSetting) },
    };
}

// An HTTP answer is shown by its status; a CoAP answer by its first header, the response code.
string DescribeTheAnswer(CurlResponse response)
{
    if (changeMethod == "http")
    {
        return response.StatusCode.ToString();
    }

    return response.Headers.First().Key;
}

// The next message for the gateway, within 5 seconds: its code, its Observe number if it has one, its Max-Age
// (option 14) and its payload.
async Task<string> ReceiveTheNextMessageAsync()
{
    byte[]? message = await ReceiveWithinFiveSecondsAsync();
    if (message is null)
    {
        return "nothing within 5 s";
    }

    await AcknowledgeIfConfirmableAsync(message);
    return Describe(message);
}

async Task<byte[]?> ReceiveWithinFiveSecondsAsync()
{
    using var timeLimit = new CancellationTokenSource(TimeSpan.FromSeconds(5));
    try
    {
        UdpReceiveResult received = await gateway.ReceiveAsync(timeLimit.Token);
        return received.Buffer;
    }
    catch (OperationCanceledException)
    {
        return null;
    }
}

// A confirmable notification is acknowledged, as RFC 7641 asks.
async Task AcknowledgeIfConfirmableAsync(byte[] message)
{
    int messageType = (message[0] >> 4) & 0b11;
    bool isConfirmable = messageType == 0;
    if (!isConfirmable)
    {
        return;
    }

    byte[] acknowledgement = [0x60, 0x00, message[2], message[3]];
    await gateway.SendAsync(acknowledgement);
}

// Options follow the header and token as (delta, length) nibbles; 0xFF starts the payload.
string Describe(byte[] message)
{
    string observe = "no Observe";
    string maxAge = "";
    int tokenLength = message[0] & 0x0F;
    int position = 4 + tokenLength;
    int optionNumber = 0;
    while (position < message.Length && message[position] != PayloadMarker)
    {
        int delta = message[position] >> 4;
        int length = message[position] & 0x0F;
        position++;
        if (delta == 13)
        {
            delta = message[position++] + 13;
        }

        if (length == 13)
        {
            length = message[position++] + 13;
        }

        optionNumber += delta;
        int optionValue = UnsignedValueAt(message, position, length);
        if (optionNumber == ObserveOption)
        {
            observe = $"Observe {optionValue}";
        }

        if (optionNumber == MaxAgeOption)
        {
            maxAge = $", Max-Age {optionValue}";
        }

        position += length;
    }

    string payload = PayloadAfter(message, position);
    int codeClass = message[1] >> 5;
    int codeDetail = message[1] & 0x1F;
    return $"{codeClass}.{codeDetail:00}, {observe}{maxAge}, \"{payload}\"";
}

static int UnsignedValueAt(byte[] message, int start, int length) =>
    message
        .Skip(start)
        .Take(length)
        .Aggregate(0, (value, nextByte) => value << 8 | nextByte);

static string PayloadAfter(byte[] message, int markerPosition)
{
    bool hasPayload = markerPosition < message.Length;
    if (!hasPayload)
    {
        return "";
    }

    int payloadStart = markerPosition + 1;
    return Encoding.UTF8.GetString(message, payloadStart, message.Length - payloadStart);
}
