// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Calls a Connect service through Curl.Api with a JSON message, as a test would.
// Run: dotnet run program.cs -- <base url of the service> <scenario>
//   greet      one unary call and one server-streaming call
//   sent       what the unary and streaming calls send, read back from the echo procedures
//   unary-error   a unary call the service refuses
//   stream-error  a streaming call whose end-of-stream message carries an error
//   no-end     a streaming reply with no end-of-stream message
//   bad-type   a call type that is neither unary nor stream
#:package Surly.Curl.Api@0.4.0-preview.20

using System.Text;
using Curl.Api;
using Curl.Api.Errors;

string serviceUrl = args[0].TrimEnd('/');
string scenario = args[1];

await using CurlClient client = CurlClient.Create();

switch (scenario)
{
    case "greet":
        Console.WriteLine(await CallAsync("unary", "/greet.v1.GreetService/Greet", """{"name":"Ada"}"""));
        Console.WriteLine(await CallAsync("stream", "/greet.v1.GreetService/GreetMany", """{"name":"Ada","count":3}"""));
        break;
    case "sent":
        Console.WriteLine(await CallAsync("unary", "/echo/Unary", """{"name":"Ada"}"""));
        Console.WriteLine(await CallAsync("stream", "/echo/Stream", "{\"name\":\"Ada\"}\n{\"name\":\"Bob\"}"));
        break;
    case "unary-error":
        Console.WriteLine(await CallAsync("unary", "/greet.v1.GreetService/Greet", "{}"));
        break;
    case "stream-error":
        Console.WriteLine(await FailureOfAsync("stream", "/greet.v1.GreetService/GreetMany", """{"count":2}"""));
        break;
    case "no-end":
        Console.WriteLine(await FailureOfAsync("stream", "/broken/Stream", body: null));
        break;
    case "bad-type":
        Console.WriteLine(await FailureOfAsync("bidi", "/echo/Unary", body: null));
        break;
    default:
        Console.Error.WriteLine($"unknown scenario: {scenario}");
        return 2;
}

return 0;

// --connect-rpc is an extension option, so it is set by its command-line name. The value is the kind
// of call; the body is the request message, or the messages one after another for a stream.
CurlRequest ConnectRequest(string callType, string path, string? body)
{
    return new CurlRequest(HttpMethod.Post, serviceUrl + path)
    {
        ExtensionOptions = [new("connect-rpc", callType)],
        Body = Encoding.UTF8.GetBytes(body ?? ""),
    };
}

async Task<string> CallAsync(string callType, string path, string? body)
{
    CurlResponse response = await client.SendAsync(ConnectRequest(callType, path, body), CancellationToken.None);
    await using Stream replies = response.Body;
    string text = await new StreamReader(replies).ReadToEndAsync();
    return $"HTTP {(int)response.StatusCode}\n{text.TrimEnd()}";
}

async Task<string> FailureOfAsync(string callType, string path, string? body)
{
    try
    {
        return await CallAsync(callType, path, body);
    }
    catch (CurlException failure)
    {
        return $"{failure.Code} ({(int)failure.Code}): {failure.Message}";
    }
}
