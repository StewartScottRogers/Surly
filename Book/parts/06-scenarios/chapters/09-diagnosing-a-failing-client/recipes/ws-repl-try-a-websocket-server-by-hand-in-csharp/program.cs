// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Drives an interactive WebSocket session, as curl --ws-repl does at a console. The extension option ws-repl
// reads its lines from the request's StandardInput, so this program hands the request one end of a pipe,
// writes each line into the other end and reads the reply from the response body, all in one process.
// Run: dotnet run program.cs -- <scenario>
//   session      a text line, a binary line, a ping and a close
//   slashes      a line starting with // and an unknown slash command
//   end-of-input no /close: the input just ends
//   too-big      a server with --max-message 10 and a line past it
//   no-echo      a server without --ws-echo
//   subprotocol  ws-repl together with ws-subprotocol
//   no-ws-repl ws-repl followed by no-ws-repl, which Curl.Api does not know
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.IO.Pipes;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

TimeSpan deadline = TimeSpan.FromSeconds(20);
string scenario = args.Length > 0 ? args[0] : "session";
await using SurlServer server = await SurlServer.StartAsync(BuildServerOptions(scenario));
using var timeLimit = new CancellationTokenSource(deadline);

// What the person types goes into the writing end; Curl.Api reads the other end as its standard input.
await using var typing = new AnonymousPipeServerStream(PipeDirection.Out);
await using var consoleInput = new AnonymousPipeClientStream(PipeDirection.In, typing.ClientSafePipeHandle);
await using CurlClient curl = CurlClient.Create();
var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}chat")
{
    ExtensionOptions = ExtensionOptionsFor(scenario),
    StandardInput = consoleInput,
};

int clientExit = 0;
string complaint = "";
string whatIsLeft = "";
try
{
    // SendAsync returns when the first reply arrives, so it is started first and awaited after the first line.
    Task<CurlResponse> sending = curl.SendAsync(request, timeLimit.Token);
    StreamReader? replies = null;
    foreach (TypedLine typed in LinesFor(scenario))
    {
        await WriteLineAsync(typing, typed.Text, timeLimit.Token);
        Console.WriteLine($"typed: {typed.Text}");
        replies ??= new StreamReader((await sending).Body, Encoding.UTF8);
        if (typed.ExpectsAReply)
        {
            Console.WriteLine($"reply: {await replies.ReadLineAsync(timeLimit.Token)}");
        }
    }

    typing.Close();
    replies ??= new StreamReader((await sending).Body, Encoding.UTF8);
    whatIsLeft = await replies.ReadToEndAsync(timeLimit.Token);
    replies.Dispose();
}
catch (CurlException failure)
{
    clientExit = 1;
    complaint = $"CurlException {(int)failure.Code} {failure.Code}: {failure.Message}";
}

Console.WriteLine($"then: {whatIsLeft.Trim()}");
Console.WriteLine($"client exit {clientExit}");
if (complaint.Length > 0)
{
    Console.WriteLine($"client said: {complaint}");
}

return 0;

static KeyValuePair<string, string?>[] ExtensionOptionsFor(string scenario) => scenario switch
{
    "subprotocol" => [new("ws-repl", null), new("ws-subprotocol", "chat")],
    "no-ws-repl" => [new("ws-repl", null), new("no-ws-repl", null)],
    _ => [new("ws-repl", null)],
};

// --ws-echo and --max-message are surl options with no SurlServerOptions property of their own.
static SurlServerOptions BuildServerOptions(string scenario)
{
    var options = new SurlServerOptions { ListenUrls = { "ws://127.0.0.1:0" } };
    if (scenario != "no-echo")
    {
        options.AdditionalArguments.Add("--ws-echo");
    }

    if (scenario == "too-big")
    {
        options.AdditionalArguments.Add("--max-message");
        options.AdditionalArguments.Add("10");
    }

    return options;
}

// A line to type, and whether the server's reply to it is printed.
static TypedLine[] LinesFor(string scenario) => scenario switch
{
    "session" => [new("hello", true), new("/binary JZ", true), new("/ping are you there", false), new("/close", false)],
    "slashes" => [new("//close is only text", true), new("/shout is not a command", true)],
    "end-of-input" => [new("one", true), new("two", true)],
    "too-big" => [new("short", true), new("this one is far too long", false)],
    _ => [],
};

static async Task WriteLineAsync(Stream typing, string text, CancellationToken cancellation)
{
    await typing.WriteAsync(Encoding.UTF8.GetBytes(text + "\n"), cancellation);
    await typing.FlushAsync(cancellation);
}

record TypedLine(string Text, bool ExpectsAReply);
