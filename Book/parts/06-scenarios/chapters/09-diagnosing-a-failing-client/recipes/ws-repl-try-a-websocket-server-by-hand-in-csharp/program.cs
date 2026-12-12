// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Drives an interactive WebSocket session, as curl --ws-repl does at a console. The extension option ws-repl
// reads its lines from the standard input of the process that runs Curl.Api, so this program starts a second
// copy of itself as the client, writes each line to that copy's standard input and reads the reply it prints.
// Run: dotnet run program.cs -- <scenario>
//   session      a text line, a binary line, a ping and a close
//   slashes      a line starting with // and an unknown slash command
//   end-of-input no /close: the input just ends
//   too-big      a server with --max-message 10 and a line past it
//   no-echo      a server without --ws-echo
//   subprotocol  ws-repl together with ws-subprotocol
//   no-ws-repl ws-repl followed by no-ws-repl, which Curl.Api does not know
#:package Surly.Surl.Api@0.1.18
#:package Surly.Curl.Api@0.4.0-preview.20

using System.Diagnostics;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

const string ClientMode = "client";
TimeSpan deadline = TimeSpan.FromSeconds(20);

if (args.Length > 0 && args[0] == ClientMode)
{
    return await RunTheClientAsync(url: args[1], scenario: args[2]);
}

string scenario = args.Length > 0 ? args[0] : "session";
await using SurlServer server = await SurlServer.StartAsync(BuildServerOptions(scenario));
using var timeLimit = new CancellationTokenSource(deadline);

using Process client = StartTheClient($"{server.BoundUrl}chat", scenario);
try
{
    foreach (TypedLine typed in LinesFor(scenario))
    {
        await TypeAsync(client, typed, timeLimit.Token);
    }

    client.StandardInput.Close();
    string whatIsLeft = await client.StandardOutput.ReadToEndAsync(timeLimit.Token);
    await client.WaitForExitAsync(timeLimit.Token);
    string complaint = (await client.StandardError.ReadToEndAsync(timeLimit.Token)).Trim();
    Console.WriteLine($"then: {whatIsLeft.Trim()}");
    Console.WriteLine($"client exit {client.ExitCode}");
    if (complaint.Length > 0)
    {
        Console.WriteLine($"client said: {complaint}");
    }
}
finally
{
    if (!client.HasExited)
    {
        client.Kill(entireProcessTree: true);
    }
}

return 0;

// What the client does: the whole of Curl.Api's part. The reply comes back as the response body.
static async Task<int> RunTheClientAsync(string url, string scenario)
{
    await using CurlClient curl = CurlClient.Create();
    var request = new CurlRequest(HttpMethod.Get, url) { ExtensionOptions = ExtensionOptionsFor(scenario) };
    try
    {
        CurlResponse response = await curl.SendAsync(request, CancellationToken.None);
        await using Stream replies = response.Body;
        await replies.CopyToAsync(Console.OpenStandardOutput());
        return 0;
    }
    catch (CurlException failure)
    {
        Console.Error.WriteLine($"CurlException {(int)failure.Code} {failure.Code}: {failure.Message}");
        return 1;
    }
}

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

static Process StartTheClient(string url, string scenario)
{
    var start = new ProcessStartInfo(Environment.ProcessPath!)
    {
        RedirectStandardInput = true,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false,
    };
    foreach (string argument in new[] { ClientMode, url, scenario })
    {
        start.ArgumentList.Add(argument);
    }

    return Process.Start(start)!;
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

static async Task TypeAsync(Process client, TypedLine typed, CancellationToken cancellation)
{
    await client.StandardInput.WriteLineAsync(typed.Text.AsMemory(), cancellation);
    await client.StandardInput.FlushAsync(cancellation);
    Console.WriteLine($"typed: {typed.Text}");
    if (typed.ExpectsAReply)
    {
        Console.WriteLine($"reply: {await client.StandardOutput.ReadLineAsync(cancellation)}");
    }
}

record TypedLine(string Text, bool ExpectsAReply);
