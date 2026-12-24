// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of a sensor-to-alert flow with Surl.Api and Curl.Api in one process: the test publishes a reading
// over MQTT as the sensor would, runs the service, which mails an alert past a limit, and checks the mail the
// server received.
// Run: dotnet run program.cs -- <scenario>
//   solution   the boiler reads 81.5 against a limit of 75
//   quiet      readings at or under the limit, and a sensor that never published
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Globalization;
using System.Text;
using Curl.Api;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "solution";

// One server is the broker and the mail server: MQTT for the sensor and the service, SMTP for the alert.
// Topics keeps the latest message on every topic under sensors/. AllowAnonymous is --allow-anonymous.
var options = new SurlServerOptions
{
    ListenUrls = { "mqtt://127.0.0.1:0", "smtp://127.0.0.1:0" },
    AllowAnonymous = true,
    RecordExchanges = true,
};
options.Topics.Add("sensors/#;retain");
await using SurlServer server = await SurlServer.StartAsync(options);
Uri mqtt = server.BoundUrls[0];
Uri smtp = server.BoundUrls[1];
await using CurlClient client = CurlClient.Create(new CurlClientOptions { Timeout = TimeSpan.FromSeconds(10) });

var mailDeliveries = new SurlEventQuery { Kind = SurlEventKind.StoreChanged, Store = StoreKind.Mail };

if (scenario == "solution")
{
    await TestAReadingPastTheLimitAsync();
}
else
{
    await TestReadingsThatSendNothingAsync();
}

return 0;

async Task TestAReadingPastTheLimitAsync()
{
    await PublishReadingAsync("boiler", "81.5");
    Console.WriteLine($"service: {await RunTheServiceAsync("boiler", 75)}");

    // The check: wait, at most 10 s, for the mail store to report a delivery, then read the message it names,
    // owner/INBOX/;UID=n.
    var delivered = (StoreChangedEvent)await server.WaitForEventAsync(mailDeliveries, TimeSpan.FromSeconds(10));
    int inboxStart = delivered.Name.IndexOf("/INBOX/", StringComparison.Ordinal);
    string owner = delivered.Name[..inboxStart];
    SurlMessagePage inbox = await server.Mail.ListMessagesAsync(owner, "INBOX");
    SurlMailMessage alert = await server.Mail.ReadMessageAsync(owner, "INBOX", inbox.Messages[0].Uid);
    string alertText = Encoding.ASCII.GetString(alert.Bytes.Span);
    Console.WriteLine($"alert: {JoinTheShownLines(alertText)}");
    Console.WriteLine($"mailbox: {inbox.Messages.Count} message(s)");

    SurlRetainedMessage? kept = await server.Messages.ReadRetainedAsync("sensors/boiler/temp");
    Console.WriteLine($"kept: {DescribeKeptReading(kept)}");
}

async Task TestReadingsThatSendNothingAsync()
{
    await PublishReadingAsync("boiler", "64.0");
    Console.WriteLine($"service: {await RunTheServiceAsync("boiler", 75)}");
    await PublishReadingAsync("kiln", "75");
    Console.WriteLine($"service: {await RunTheServiceAsync("kiln", 75)}");
    Console.WriteLine($"deliveries: {server.FindEvents(mailDeliveries).Count}");
    Console.WriteLine($"service: {await RunTheServiceAsync("pump", 75)}");
}

// The sensor: a POST to the topic's URL publishes the body at QoS 0, which the broker does not acknowledge, so
// the call can return before the reading is kept. Wait, at most 10 s, for the exchange to end: by then the
// broker has applied it. Take the last sequence before the POST, or the wait could miss an exchange that ended.
async Task PublishReadingAsync(string sensor, string reading)
{
    long lastSequence = server.FindEvents(new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded })
        .Select(endedEvent => (long)endedEvent.Sequence)
        .DefaultIfEmpty(0)
        .Max();
    var publish = new CurlRequest(HttpMethod.Post, $"{mqtt}sensors/{sensor}/temp") { Body = Encoding.ASCII.GetBytes(reading) };
    CurlResponse published = await client.SendAsync(publish, CancellationToken.None);
    await published.Body.DisposeAsync();

    var nextEnded = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded, AfterSequence = lastSequence };
    await server.WaitForEventAsync(nextEnded, TimeSpan.FromSeconds(10));
}

// The service under test: reads a sensor's latest reading and past the limit mails ops@example.com.
async Task<string> RunTheServiceAsync(string sensor, double limit)
{
    string reading = await ReadLatestReadingAsync($"sensors/{sensor}/temp");
    if (reading.Length == 0)
    {
        return $"no reading from {sensor}";
    }

    bool isPastTheLimit = double.Parse(reading, CultureInfo.InvariantCulture) > limit;
    if (!isPastTheLimit)
    {
        return $"no alert for {sensor} at {reading}";
    }

    await MailTheAlertAsync(sensor, reading, limit);
    return $"alert sent for {sensor} at {reading}";
}

// Tries five times, a second apart, before giving up with an empty reading.
async Task<string> ReadLatestReadingAsync(string topic)
{
    for (int attempt = 1; attempt <= 5; attempt++)
    {
        if (attempt > 1)
        {
            await Task.Delay(TimeSpan.FromSeconds(1));
        }

        string reading = await SubscribeOnceAsync(topic);
        if (reading.Length > 0)
        {
            return reading;
        }
    }

    return "";
}

// A subscriber is sent the topic's length in two bytes, the topic, then the payload.
async Task<string> SubscribeOnceAsync(string topic)
{
    CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, $"{mqtt}{topic}"), CancellationToken.None);
    await using Stream body = response.Body;
    using var received = new MemoryStream();
    await body.CopyToAsync(received);

    int headerLength = 2 + topic.Length;
    byte[] payload = received.ToArray().Skip(headerLength).ToArray();
    return Encoding.ASCII.GetString(payload);
}

async Task MailTheAlertAsync(string sensor, string reading, double limit)
{
    string message =
        $"From: sensors@example.com\r\nTo: ops@example.com\r\nSubject: {sensor} at {reading} C\r\n\r\n{sensor} reads {reading} C, past the limit of {limit} C.\r\n";
    var mail = new CurlRequest(HttpMethod.Put, smtp.ToString())
    {
        Mail = new CurlMailOptions { MailFrom = "sensors@example.com", MailRecipients = ["ops@example.com"] },
        Body = CurlContent.FromStream(new MemoryStream(Encoding.ASCII.GetBytes(message))),
    };
    CurlResponse sent = await client.SendAsync(mail, CancellationToken.None);
    await sent.Body.DisposeAsync();
}

// Leaves out the Received: lines surl adds, which differ from run to run, and the blank lines.
static string JoinTheShownLines(string message)
{
    IEnumerable<string> shownLines = message
        .Split("\r\n")
        .Where(line => line.Length > 0)
        .Where(line => !line.StartsWith("Received:", StringComparison.Ordinal));
    return string.Join(" | ", shownLines);
}

static string DescribeKeptReading(SurlRetainedMessage? kept)
{
    if (kept is null)
    {
        return "nothing";
    }

    return Encoding.UTF8.GetString(kept.Payload.Span);
}
