// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of a WebSocket chat round trip with Surl.Api and Curl.Api in one process: surl echoes every message,
// the client sends three chat messages, and the test checks each comes back in order, then what the server sent.
// Run: dotnet run program.cs -- <scenario>
//   solution   three messages and a close
//   too-big    a message past the server's --max-message
//   no-echo    a server without --ws-echo
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

const int TextOpcode = 1;
const int CloseOpcode = 8;

string scenario = args.Length > 0 ? args[0] : "solution";

await using SurlServer server = await SurlServer.StartAsync(BuildServerOptions(scenario));
await using CurlClient client = CurlClient.Create();
using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
string chatUrl = $"{server.BoundUrl}chat";

if (scenario == "no-echo")
{
    await TryToConnectAsync();
    return 0;
}

await using CurlWebSocket socket = await client.ConnectWebSocketAsync(chatUrl, deadline.Token);

if (scenario == "too-big")
{
    await SendAMessageTooBigAsync();
    return 0;
}

await ChatAndCheckTheEchoesAsync();

// The client closes; the server answers with a close frame echoing the code.
await socket.CloseAsync(1000, "done", deadline.Token);
CurlWebSocketMessage closed = await socket.ReceiveAsync(deadline.Token);
Console.WriteLine($"close: {closed.Type} {closed.CloseStatus}");

await PrintWhatTheServerSentAsync();
return 0;

// --ws-echo makes the WebSocket server send every whole message back; it has no SurlServerOptions property.
static SurlServerOptions BuildServerOptions(string scenario)
{
    var options = new SurlServerOptions { ListenUrls = { "ws://127.0.0.1:0" }, RecordExchanges = true };
    if (scenario != "no-echo")
    {
        options.AdditionalArguments.Add("--ws-echo");
    }

    if (scenario == "too-big")
    {
        options.AdditionalArguments.Add("--max-message");
        options.AdditionalArguments.Add("1k");
    }

    return options;
}

async Task TryToConnectAsync()
{
    try
    {
        await using CurlWebSocket refused = await client.ConnectWebSocketAsync(chatUrl, deadline.Token);
    }
    catch (CurlException failed)
    {
        Console.WriteLine($"connect: CurlException {(int)failed.Code} {failed.Code}");
    }
}

async Task SendAMessageTooBigAsync()
{
    await socket.SendTextAsync(new string('x', 2000), deadline.Token);
    CurlWebSocketMessage answer = await socket.ReceiveAsync(deadline.Token);
    Console.WriteLine($"answer: {answer.Type} {answer.CloseStatus}");
}

// The chat: send three messages, then read three; an echo server answers each whole message, in order.
async Task ChatAndCheckTheEchoesAsync()
{
    string[] chat = ["hi", "how are you?", "bye for now"];
    foreach (string line in chat)
    {
        await socket.SendTextAsync(line, deadline.Token);
    }

    var echoed = new List<string>();
    for (int received = 0; received < chat.Length; received++)
    {
        CurlWebSocketMessage message = await socket.ReceiveAsync(deadline.Token);
        echoed.Add($"{message.Type} \"{message.Text}\"");
    }

    IEnumerable<string> expectedEchoes = chat.Select(line => $"Text \"{line}\"");
    bool isEchoedInOrder = echoed.SequenceEqual(expectedEchoes);
    Console.WriteLine($"echoed: {string.Join(", ", echoed)}");
    Console.WriteLine($"in order: {isEchoedInOrder}");
}

// The server's record: wait, at most 10 s, for the exchange to end, then read the frames it sent after the
// 101 head.
async Task PrintWhatTheServerSentAsync()
{
    await server.WaitForEventAsync(new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded }, TimeSpan.FromSeconds(10));
    byte[] sent = server.Exchanges.Single().Sent;
    string sentText = Encoding.ASCII.GetString(sent);
    int framesStart = sentText.IndexOf("\r\n\r\n", StringComparison.Ordinal) + 4;
    string statusLine = sentText.Split("\r\n")[0];
    List<string> frames = DescribeFrames(sent, framesStart);
    Console.WriteLine($"server sent: {statusLine}, then {string.Join(", ", frames)}");
}

// A server frame is unmasked: a byte of FIN and opcode, a length under 126 here, then the payload.
static List<string> DescribeFrames(byte[] sent, int framesStart)
{
    var frames = new List<string>();
    int at = framesStart;
    while (at < sent.Length)
    {
        int opcode = sent[at] & 0x0F;
        int length = sent[at + 1] & 0x7F;
        byte[] payload = sent[(at + 2)..(at + 2 + length)];
        frames.Add(DescribeFrame(opcode, payload));
        at += 2 + length;
    }

    return frames;
}

static string DescribeFrame(int opcode, byte[] payload) => opcode switch
{
    TextOpcode => $"text \"{Encoding.UTF8.GetString(payload)}\"",
    CloseOpcode => $"close {payload[0] << 8 | payload[1]}",
    _ => $"opcode {opcode}",
};
