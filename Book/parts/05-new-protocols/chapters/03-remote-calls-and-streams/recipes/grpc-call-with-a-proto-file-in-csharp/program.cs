// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Calls a gRPC method by its field numbers, as a .proto file gives them, and by reflection, with Surl.Api,
// Curl.Api and the framework's HttpClient, in one process. Run: dotnet run program.cs
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Buffers.Binary;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

// What echo.proto says, as numbers: EchoRequest { string message = 1; uint32 count = 2; }
// and EchoReply { string message = 1; uint32 index = 2; }. A .proto file is these names and numbers;
// on the wire only the numbers are sent.
const int MessageField = 1;
const int CountField = 2;
const int IndexField = 2;

// The server, in-process: port 0 takes a free one. surl.test.Echo and reflection are built in.
await using SurlServer server = await SurlServer.StartAsync(new SurlServerOptions
{
    ListenUrls = { "grpc://127.0.0.1:0" },
    AllowAnonymous = true,
});
using var http = new HttpClient();
string serverRoot = $"http://127.0.0.1:{server.BoundUrl.Port}/";

// With the file: the program encodes the request itself and decodes the reply itself.
byte[] echoRequest = EncodeTextField(MessageField, "hello");
GrpcReply echoReply = await CallByHandAsync("surl.test.Echo/Echo", echoRequest);
byte[] echoed = echoReply.Messages[0];
Console.WriteLine($"echo: request {Convert.ToHexString(echoRequest)}, reply {Convert.ToHexString(echoed)}, message {ReadField(echoed, MessageField)}, status {echoReply.Status}");

byte[] expandRequest = [.. EncodeTextField(MessageField, "hi"), .. EncodeNumberField(CountField, 2)];
GrpcReply expandReply = await CallByHandAsync("surl.test.Echo/Expand", expandRequest);
IEnumerable<string> expandedMessages = expandReply.Messages
    .Select(message => $"{ReadField(message, MessageField)}/{ReadField(message, IndexField)}");
Console.WriteLine($"expand: {expandReply.Messages.Count} replies: {string.Join(", ", expandedMessages)}");

// A field number the type does not have is not an error for the server; it reads nothing from it.
GrpcReply unknownFieldReply = await CallByHandAsync("surl.test.Echo/Echo", EncodeTextField(9, "hello"));
Console.WriteLine($"field 9: reply message [{ReadField(unknownFieldReply.Messages[0], MessageField)}], status {unknownFieldReply.Status}");

// Without the file: server reflection answers with the services it serves. The question is a
// ServerReflectionRequest whose field 7, list_services, is set to an empty string.
GrpcReply reflectionReply = await CallByHandAsync("grpc.reflection.v1.ServerReflection/ServerReflectionInfo", EncodeTextField(7, ""));
Console.WriteLine($"reflection lists: {string.Join(", ", ServiceNamesIn(reflectionReply.Messages[0]))}");

// Curl.Api calls by reflection alone: it finds the types itself and sends an empty request, so the
// reply is the empty reply, printed as JSON; the same empty request by hand is a reply of no bytes.
await using CurlClient client = CurlClient.Create();
string curlReplyText = await CallWithCurlApiAsync("surl.test.Echo/Echo");
Console.WriteLine($"Curl.Api, no body: {curlReplyText.Trim()}");
GrpcReply emptyReply = await CallByHandAsync("surl.test.Echo/Echo", []);
Console.WriteLine($"by hand, empty request: reply of {emptyReply.Messages[0].Length} bytes");

// Curl.Api refuses what reflection cannot find, as a CurlException with curl's own exit code.
await ShowTheRefusalAsync("unknown service", "surl.test.Other/Echo");
await ShowTheRefusalAsync("unknown method", "surl.test.Echo/Shout");
return 0;

async Task<string> CallWithCurlApiAsync(string method)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{method}");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    using var reader = new StreamReader(body);
    return await reader.ReadToEndAsync();
}

async Task ShowTheRefusalAsync(string label, string method)
{
    try
    {
        var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{method}");
        await client.SendAsync(request, CancellationToken.None);
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"Curl.Api, {label}: CurlException {(int)failure.Code} {failure.Code}");
    }
}

// One call: HTTP/2 with prior knowledge, a POST of one length-prefixed message, and the status in the trailers.
async Task<GrpcReply> CallByHandAsync(string method, byte[] message)
{
    using var content = new ByteArrayContent(Frame(message))
    {
        Headers = { ContentType = new MediaTypeHeaderValue("application/grpc") },
    };
    using var request = new HttpRequestMessage(HttpMethod.Post, serverRoot + method)
    {
        Content = content,
        Version = HttpVersion.Version20,
        VersionPolicy = HttpVersionPolicy.RequestVersionExact,
    };
    request.Headers.TryAddWithoutValidation("TE", "trailers");
    using HttpResponseMessage response = await http.SendAsync(request);
    byte[] responseBody = await response.Content.ReadAsByteArrayAsync();
    List<byte[]> messages = Unframe(responseBody);
    string status = response.TrailingHeaders.TryGetValues("grpc-status", out IEnumerable<string>? statusValues)
        ? statusValues.First()
        : "none";
    return new GrpcReply(messages, status);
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

// Protocol Buffers by hand: a field is its number and wire type, then a length and bytes, or a varint.
static byte[] EncodeTextField(int fieldNumber, string value)
{
    byte tag = (byte)(fieldNumber << 3 | 2);
    return [tag, (byte)value.Length, .. Encoding.UTF8.GetBytes(value)];
}

static byte[] EncodeNumberField(int fieldNumber, int value)
{
    byte tag = (byte)(fieldNumber << 3);
    return [tag, (byte)value];
}

static IEnumerable<ProtobufField> DecodeFields(byte[] message)
{
    int position = 0;
    while (position < message.Length)
    {
        int fieldNumber = message[position] >> 3;
        int wireType = message[position] & 7;
        position++;
        bool isVarint = wireType == 0;
        if (isVarint)
        {
            yield return new ProtobufField(fieldNumber, [], message[position]);
            position++;
            continue;
        }

        int length = message[position];
        position++;
        yield return new ProtobufField(fieldNumber, message[position..(position + length)], 0);
        position += length;
    }
}

// A field that is absent reads as its default: 0 for the number field 2, empty for text.
static string ReadField(byte[] message, int fieldNumber)
{
    ProtobufField? field = DecodeFields(message)
        .FirstOrDefault(candidate => candidate.Number == fieldNumber);
    if (field is null)
    {
        return fieldNumber == 2 ? "0" : "";
    }

    if (field.Bytes.Length > 0)
    {
        return Encoding.UTF8.GetString(field.Bytes);
    }

    return field.Value.ToString();
}

// ServerReflectionResponse.list_services_response is field 6, holding repeated service, each with a name.
static IEnumerable<string> ServiceNamesIn(byte[] reflectionResponse) =>
    DecodeFields(reflectionResponse)
        .Where(field => field.Number == 6)
        .SelectMany(listServicesResponse => DecodeFields(listServicesResponse.Bytes))
        .Select(service => DecodeFields(service.Bytes).First())
        .Select(serviceName => Encoding.UTF8.GetString(serviceName.Bytes));

record GrpcReply(List<byte[]> Messages, string Status);

record ProtobufField(int Number, byte[] Bytes, int Value);
