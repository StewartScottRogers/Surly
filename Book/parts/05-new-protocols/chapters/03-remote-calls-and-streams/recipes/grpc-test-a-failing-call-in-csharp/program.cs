// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Makes a gRPC server fail calls with chosen statuses and reads the statuses back, with Surl.Api and the
// framework's HttpClient, in one process. Run: dotnet run program.cs
#:package Surly.Surl.Api@0.4.0-preview.29

using System.Buffers.Binary;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Surl.Api;

// EchoRequest { string message = 1; uint32 count = 2; int32 status_code = 3; string status_message = 4;
//               uint32 delay_milliseconds = 5; }
const int MessageField = 1;
const int CountField = 2;
const int StatusCodeField = 3;
const int StatusMessageField = 4;
const int DelayField = 5;

string[] statusNames =
[
    "OK", "CANCELLED", "UNKNOWN", "INVALID_ARGUMENT", "DEADLINE_EXCEEDED", "NOT_FOUND", "ALREADY_EXISTS",
    "PERMISSION_DENIED", "RESOURCE_EXHAUSTED", "FAILED_PRECONDITION", "ABORTED", "OUT_OF_RANGE",
    "UNIMPLEMENTED", "INTERNAL", "UNAVAILABLE", "DATA_LOSS", "UNAUTHENTICATED",
];

// The server, in-process: port 0 takes a free one. surl.test.Echo is built in.
await using SurlServer server = await SurlServer.StartAsync(new SurlServerOptions
{
    ListenUrls = { "grpc://127.0.0.1:0" },
    AllowAnonymous = true,
});
using var http = new HttpClient();
string serverRoot = $"http://127.0.0.1:{server.BoundUrl.Port}/";

await CallAndReportAsync("not found", "Echo", [.. EncodeTextField(StatusMessageField, "no such order"), .. EncodeNumberField(StatusCodeField, 5)]);
await CallAndReportAsync("invalid", "Echo", [.. EncodeTextField(StatusMessageField, "quantity must be positive"), .. EncodeNumberField(StatusCodeField, 3)]);
await CallAndReportAsync("no message", "Echo", EncodeNumberField(StatusCodeField, 14));
await CallAndReportAsync("zero", "Echo", [.. EncodeTextField(MessageField, "order 7"), .. EncodeNumberField(StatusCodeField, 0)]);
await CallAndReportAsync("percent", "Echo", [.. EncodeTextField(StatusMessageField, "disk 100% full"), .. EncodeNumberField(StatusCodeField, 9)]);
await CallAndReportAsync("out of range", "Echo", [.. EncodeTextField(StatusMessageField, "odd"), .. EncodeNumberField(StatusCodeField, 99)]);
byte[] failPartWayRequest =
[
    .. EncodeTextField(MessageField, "s"),
    .. EncodeNumberField(CountField, 3),
    .. EncodeNumberField(StatusCodeField, 13),
    .. EncodeTextField(StatusMessageField, "boom"),
];
await CallAndReportAsync("part way", "Expand", failPartWayRequest);
await CallAndReportAsync("server deadline", "Echo", EncodeNumberField(StatusCodeField, 4));
await GiveUpAfterOneSecondAsync();
return 0;

// The client's own deadline is not a status: the server holds the reply back and the client stops waiting.
async Task GiveUpAfterOneSecondAsync()
{
    byte[] slowRequest = [.. EncodeTextField(MessageField, "x"), .. EncodeNumberField(DelayField, 3000)];
    try
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(1));
        await CallAsync("Echo", slowRequest, deadline.Token);
        Console.WriteLine("client gives up: the reply came");
    }
    catch (OperationCanceledException)
    {
        Console.WriteLine("client gives up: no status, the call was cancelled after 1 s");
    }
}

// One call, and what curl would have made of it: the status, its message, the replies, and the exit code.
async Task CallAndReportAsync(string label, string method, byte[] request)
{
    GrpcOutcome outcome = await CallAsync(method, request, CancellationToken.None);
    int curlExitCode = outcome.Status == 0 ? 0 : 22;
    string statusName = statusNames[outcome.Status];
    Console.WriteLine($"{label}: status {outcome.Status} ({statusName}), message [{outcome.Message}], replies {outcome.Replies.Count}, curl exit {curlExitCode}");
}

// A gRPC call is HTTP/2 with prior knowledge, a POST of one length-prefixed message, and the status in the
// trailers; a call that fails before any reply has them in the headers instead.
async Task<GrpcOutcome> CallAsync(string method, byte[] message, CancellationToken cancellation)
{
    using var content = new ByteArrayContent(Frame(message))
    {
        Headers = { ContentType = new MediaTypeHeaderValue("application/grpc") },
    };
    using var request = new HttpRequestMessage(HttpMethod.Post, $"{serverRoot}surl.test.Echo/{method}")
    {
        Content = content,
        Version = HttpVersion.Version20,
        VersionPolicy = HttpVersionPolicy.RequestVersionExact,
    };
    request.Headers.TryAddWithoutValidation("TE", "trailers");
    using HttpResponseMessage response = await http.SendAsync(request, cancellation);
    byte[] responseBody = await response.Content.ReadAsByteArrayAsync(cancellation);
    List<byte[]> replies = Unframe(responseBody);
    int status = int.Parse(TrailerOrHeader(response, "grpc-status"));
    string statusMessage = Uri.UnescapeDataString(TrailerOrHeader(response, "grpc-message"));
    return new GrpcOutcome(replies, status, statusMessage);
}

static string TrailerOrHeader(HttpResponseMessage response, string name)
{
    if (response.TrailingHeaders.TryGetValues(name, out IEnumerable<string>? trailerValues))
    {
        return trailerValues.First();
    }

    if (response.Headers.TryGetValues(name, out IEnumerable<string>? headerValues))
    {
        return headerValues.First();
    }

    return "";
}

// Each gRPC message is a flag byte, a four-byte big-endian length, then the message.
static byte[] Frame(byte[] message)
{
    byte[] length = new byte[4];
    BinaryPrimitives.WriteInt32BigEndian(length, message.Length);
    return [0, .. length, .. message];
}

static List<byte[]> Unframe(byte[] responseBody)
{
    var messages = new List<byte[]>();
    int position = 0;
    while (position < responseBody.Length)
    {
        int length = BinaryPrimitives.ReadInt32BigEndian(responseBody.AsSpan(position + 1, 4));
        int messageStart = position + 5;
        messages.Add(responseBody[messageStart..(messageStart + length)]);
        position = messageStart + length;
    }

    return messages;
}

// Protocol Buffers by hand: a field is its number and a wire type, then a length and bytes or a varint.
static byte[] EncodeTextField(int fieldNumber, string value)
{
    byte tag = (byte)(fieldNumber << 3 | 2);
    return [tag, (byte)value.Length, .. Encoding.UTF8.GetBytes(value)];
}

// A varint carries seven bits a byte, lowest first; the top bit says another byte follows.
static byte[] EncodeNumberField(int fieldNumber, int value)
{
    byte tag = (byte)(fieldNumber << 3);
    var bytes = new List<byte> { tag };
    int remaining = value;
    while (remaining > 127)
    {
        bytes.Add((byte)(remaining | 128));
        remaining >>= 7;
    }

    bytes.Add((byte)remaining);
    return [.. bytes];
}

record GrpcOutcome(List<byte[]> Replies, int Status, string Message);
