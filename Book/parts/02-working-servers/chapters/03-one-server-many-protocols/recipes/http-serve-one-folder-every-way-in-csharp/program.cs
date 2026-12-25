// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// One Surl.Api server with six listen URLs over one store; Curl.Api fetches the same file from each
// and compares the bytes with the ones served.
// Run: dotnet run program.cs [-- mode]
//   (none)        fetch hello.txt six ways
//   no-anonymous  the same server without AllowAnonymous
//   replaced      replace hello.txt in the store after the start, then fetch it six ways
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string mode = args.Length > 0 ? args[0] : "";
bool shouldAllowAnonymous = mode != "no-anonymous";
bool shouldReplaceTheFile = mode == "replaced";

byte[] servedBytes = "hello from surl\n"u8.ToArray();

// One store, six listeners, each on a free port. AllowAnonymous lets curl's anonymous FTP login in.
var options = new SurlServerOptions
{
    ListenUrls =
    {
        "http://127.0.0.1:0",
        "ftp://127.0.0.1:0",
        "tftp://127.0.0.1:0",
        "gopher://127.0.0.1:0",
        "dict://127.0.0.1:0",
        "ws://127.0.0.1:0",
    },
    AllowAnonymous = shouldAllowAnonymous,
};
options.Files["hello.txt"] = servedBytes;
await using SurlServer server = await SurlServer.StartAsync(options);

if (shouldReplaceTheFile)
{
    // The one store all six listeners read, changed while they serve.
    servedBytes = "replaced while running\n"u8.ToArray();
    await server.Files.PutAsync("/hello.txt", servedBytes, CancellationToken.None);
}

string dictDefinition = AsDictDefinition(servedBytes);

// Where the file is on each: Gopher puts item type 0 before the path; DICT looks up the headword.
string[] pathsInListenOrder = ["hello.txt", "hello.txt", "hello.txt", "0/hello.txt", "d:hello.txt", "hello.txt"];

await using CurlClient client = CurlClient.Create();
for (int listener = 0; listener < pathsInListenOrder.Length; listener++)
{
    Uri boundUrl = server.BoundUrls[listener];
    // Joined as text: as a relative Uri, d:hello.txt would read as a Windows drive.
    string fileUrl = $"{boundUrl}{pathsInListenOrder[listener]}";
    await FetchAndReportAsync(client, boundUrl.Scheme, fileUrl, servedBytes, dictDefinition);
}

return 0;

static async Task FetchAndReportAsync(CurlClient client, string scheme, string fileUrl, byte[] servedBytes, string dictDefinition)
{
    try
    {
        byte[] receivedBytes = await FetchAsync(client, fileUrl);
        string verdict = DescribeWhatArrived(receivedBytes, servedBytes, dictDefinition);
        Console.WriteLine($"{scheme}: {receivedBytes.Length} bytes, {verdict}");
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{scheme}: CurlException {failure.Code} ({(int)failure.Code})");
    }
}

static string DescribeWhatArrived(byte[] receivedBytes, byte[] servedBytes, string dictDefinition)
{
    bool isTheServedBytes = receivedBytes.AsSpan().SequenceEqual(servedBytes);
    if (isTheServedBytes)
    {
        return "the served bytes";
    }

    bool isADictReplyHoldingThem = Encoding.UTF8.GetString(receivedBytes).Contains(dictDefinition);
    if (isADictReplyHoldingThem)
    {
        return "a DICT reply holding them";
    }

    return "something else";
}

// DICT sends the definition with its lines ended in CR LF, then a line holding a dot.
static string AsDictDefinition(byte[] servedBytes)
{
    string textWithCrLf = Encoding.UTF8.GetString(servedBytes).Replace("\n", "\r\n");
    return "\r\n" + textWithCrLf + ".\r\n";
}

// A WebSocket file arrives as one message; the other five are one SendAsync each.
static async Task<byte[]> FetchAsync(CurlClient client, string fileUrl)
{
    bool isWebSocket = fileUrl.StartsWith("ws:");
    if (isWebSocket)
    {
        return await ReceiveFirstMessageAsync(client, fileUrl);
    }

    var request = new CurlRequest(HttpMethod.Get, fileUrl);
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    var receivedBody = new MemoryStream();
    await body.CopyToAsync(receivedBody);
    return receivedBody.ToArray();
}

static async Task<byte[]> ReceiveFirstMessageAsync(CurlClient client, string fileUrl)
{
    await using CurlWebSocket socket = await client.ConnectWebSocketAsync(fileUrl, CancellationToken.None);
    CurlWebSocketMessage message = await socket.ReceiveAsync(CancellationToken.None);
    return message.Data.ToArray();
}
