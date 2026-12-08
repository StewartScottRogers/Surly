// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Sends each message to a WebSocket server with libcurl's curl_ws_send and prints what
// curl_ws_recv brings back, through Libcurl, the libcurl API for C#.
// Run: dotnet run ws-echo.cs -- <ws-url> <message>...
#:package Surly.Libcurl@0.4.0-preview.15

using System.Buffers.Binary;
using System.Text;
using Curl.Api.Codes;
using Curl.Api.EngineContracts.WebSocket;
using Libcurl.Easy;
using Libcurl.Global;
using Libcurl.Options;
using Libcurl.WebSocket;

const long UpgradeToWebSocketThenStop = 2L;
const ushort NormalClosure = 1000;
const int ExitCodeWhenServerClosedFirst = 1;

if (args.Length < 1)
{
    Console.Error.WriteLine("usage: dotnet run ws-echo.cs -- <ws-url> <message>...");
    return 2;
}

string serverUrl = args[0];
string[] messages = args[1..];

await using CurlLibrary library = CurlGlobal.Init();         // curl_global_init
using CurlEasy easy = library.EasyInit();                    // curl_easy_init
easy.SetOption(CurlOption.Url, serverUrl);
easy.SetOption(CurlOption.ConnectOnly, UpgradeToWebSocketThenStop);
CurlCode result = easy.Perform();                            // curl_easy_perform
if (result != CurlCode.Ok)
{
    return Fail(result);
}

// Deliberately small, so a longer message takes several curl_ws_recv calls.
byte[] receiveBuffer = new byte[64];

foreach (string message in messages)
{
    result = easy.WebSocketSend(Encoding.UTF8.GetBytes(message), out _, 0, CurlWebSocketFlags.Text);
    if (result != CurlCode.Ok)
    {
        return Fail(result);
    }

    result = ReceiveMessage(out CurlWebSocketFlags flags, out byte[] payload);
    if (result != CurlCode.Ok)
    {
        return Fail(result);
    }

    bool hasServerClosed = flags.HasFlag(CurlWebSocketFlags.Close);
    if (hasServerClosed)
    {
        Console.WriteLine(DescribeClose(payload));
        return ExitCodeWhenServerClosedFirst;
    }

    string echo = Encoding.UTF8.GetString(payload);
    Console.WriteLine($"{flags} {payload.Length}: {echo}");
}

result = CloseNormally();
if (result != CurlCode.Ok)
{
    return Fail(result);
}

return 0;

// Close with 1000, normal closure, and wait for the server's CLOSE in answer.
CurlCode CloseNormally()
{
    byte[] normalClosurePayload = new byte[2];
    BinaryPrimitives.WriteUInt16BigEndian(normalClosurePayload, NormalClosure);
    CurlCode sendResult = easy.WebSocketSend(normalClosurePayload, out _, 0, CurlWebSocketFlags.Close);
    if (sendResult != CurlCode.Ok)
    {
        return sendResult;
    }

    CurlCode receiveResult = ReceiveMessage(out _, out byte[] serverClosePayload);
    if (receiveResult != CurlCode.Ok)
    {
        return receiveResult;
    }

    Console.WriteLine(DescribeClose(serverClosePayload));
    return CurlCode.Ok;
}

// curl_ws_recv until a whole message is in: CURLE_AGAIN means nothing has arrived yet, and a
// frame's bytesleft (and CURLWS_CONT) say whether more of the message is still to come.
CurlCode ReceiveMessage(out CurlWebSocketFlags flags, out byte[] payload)
{
    var wholeMessage = new MemoryStream();
    flags = CurlWebSocketFlags.None;
    while (true)
    {
        CurlCode code = easy.WebSocketRecv(receiveBuffer, out int receivedLength, out CurlWebSocketFrame? frame);
        if (code == CurlCode.Again)
        {
            Thread.Sleep(10);
            continue;
        }

        if (code != CurlCode.Ok)
        {
            payload = wholeMessage.ToArray();
            return code;
        }

        wholeMessage.Write(receiveBuffer, 0, receivedLength);
        flags = frame!.Value.Flags;
        bool isFrameComplete = frame.Value.BytesLeft == 0;
        bool isContinued = flags.HasFlag(CurlWebSocketFlags.Continuation);
        if (isFrameComplete && !isContinued)
        {
            payload = wholeMessage.ToArray();
            return CurlCode.Ok;
        }
    }
}

// A CLOSE frame's payload starts with a two-byte status code, if it has one.
static string DescribeClose(byte[] payload)
{
    bool hasStatusCode = payload.Length >= 2;
    if (!hasStatusCode)
    {
        return "close";
    }

    ushort statusCode = BinaryPrimitives.ReadUInt16BigEndian(payload);
    return $"close {statusCode}";
}

int Fail(CurlCode code)
{
    Console.Error.WriteLine($"curl error {(int)code} ({code}): {easy.ErrorText}");
    return (int)code;
}
