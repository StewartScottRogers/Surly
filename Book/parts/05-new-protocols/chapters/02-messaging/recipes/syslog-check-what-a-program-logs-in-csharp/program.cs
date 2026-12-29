// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A syslog collector inside the test: messages are sent to it and read back from the log of their topic.
// Run: dotnet run program.cs [-- case]
//   (no argument)     two messages of one facility and severity
//   older-format      a message in the BSD format of older devices
//   malformed         a datagram that is not syslog
//   nothing-logged    a topic no message has reached
//   unknown-severity  a severity that does not exist
#:package Surly.Surl.Api@0.4.0-preview.38
#:package Surly.Curl.Api@0.4.0-preview.33

using System.Net.Sockets;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "two-messages";

// The collector, on a free port. Nobody can log in over syslog, so AllowAnonymous is needed.
var options = new SurlServerOptions { ListenUrls = { "syslog://127.0.0.1:0" }, AllowAnonymous = true };
await using SurlServer server = await SurlServer.StartAsync(options);
await using CurlClient client = CurlClient.Create();

try
{
    switch (scenario)
    {
        case "older-format":
            await SendDatagramAsync("<34>Oct 11 22:14:15 mymachine su: 'su root' failed for lonvick");
            await ShowLogAsync("syslog/auth/crit", expectedCount: 1);
            break;
        case "malformed":
            await SendDatagramAsync("disk full");
            await ShowLogAsync("syslog/malformed", expectedCount: 1);
            break;
        case "nothing-logged":
            await ShowMissingLogAsync("syslog/local0/error");
            break;
        case "unknown-severity":
            await SendMessageAsync("loud", "disk full");
            break;
        default:
            await SendMessageAsync("error", "disk full");
            await ShowLogAsync("syslog/local0/error", expectedCount: 1, isShown: false);
            await SendMessageAsync("error", "giving up");
            await ShowLogAsync("syslog/local0/error", expectedCount: 2);
            break;
    }
}
catch (CurlException failure)
{
    Console.WriteLine($"curl error {(int)failure.Code}: {failure.Message}");
    return (int)failure.Code;
}

return 0;

// The program under test, played by curl: the body is the text, and the query sets the rest of the message.
async Task SendMessageAsync(string severity, string text)
{
    string query = $"facility=local0&severity={severity}&app=backup&host=web1&time=2026-12-25T10:00:00Z";
    var request = new CurlRequest(HttpMethod.Post, $"{server.BoundUrl}?{query}")
    {
        Body = CurlContent.FromBytes(Encoding.UTF8.GetBytes(text)),
    };
    await client.SendAsync(request, CancellationToken.None);
}

// A device that writes its own bytes: one datagram is one message.
async Task SendDatagramAsync(string message)
{
    using var device = new UdpClient();
    await device.SendAsync(Encoding.UTF8.GetBytes(message), "127.0.0.1", server.BoundUrl.Port);
}

// Syslog has no reply, so a sent message may not have arrived yet: read until it has, for at most ten seconds.
async Task ShowLogAsync(string topic, int expectedCount, bool isShown = true)
{
    using var patience = new CancellationTokenSource(TimeSpan.FromSeconds(10));
    SurlLogPage? log = await TryReadLogAsync(topic);
    while (log is null || log.Records.Count < expectedCount)
    {
        await Task.Delay(50, patience.Token);
        log = await TryReadLogAsync(topic);
    }

    if (!isShown)
    {
        return;
    }

    Console.WriteLine(topic);
    foreach (SurlLogRecord record in log.Records)
    {
        Console.WriteLine($"  {record.Offset} {Encoding.UTF8.GetString(record.Payload.Span)}");
    }
}

async Task ShowMissingLogAsync(string topic)
{
    SurlLogPage? log = await TryReadLogAsync(topic);
    string description = log is null ? "no log" : $"{log.Records.Count} messages";
    Console.WriteLine($"{topic}: {description}");
}

// A topic has a log once a message has reached it.
async Task<SurlLogPage?> TryReadLogAsync(string topic)
{
    try
    {
        return await server.Messages.ReadLogAsync(topic);
    }
    catch (SurlNotFoundException)
    {
        return null;
    }
}
