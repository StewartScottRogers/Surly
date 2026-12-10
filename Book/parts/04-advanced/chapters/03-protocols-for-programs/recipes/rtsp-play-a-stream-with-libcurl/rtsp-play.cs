// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Plays one RTSP stream with libcurl's CURLOPT_RTSP_REQUEST, through Libcurl, the libcurl API
// for C#: DESCRIBE, SETUP, PLAY, RECEIVE until the last RTP packet, TEARDOWN. The RTP payloads
// are saved, in order, to the output file.
// Run: dotnet run rtsp-play.cs -- <rtsp-url> <output-file> [transport]
#:package Surly.Libcurl@0.4.0-preview.17

using System.Text;
using Curl.Api.Callbacks;
using Curl.Api.Codes;
using Curl.Api.Options.Protocols;
using Libcurl.Easy;
using Libcurl.Global;
using Libcurl.Info;
using Libcurl.Options;

const int StatusOk = 200;
const int TransferFailed = -1;
const int ExitCodeForRefusal = 22;                           // what curl -f exits with
const int RtpChannel = 0;
const int RtpHeaderLength = 12;
const int InterleavedFrameHeaderLength = 4;
const byte RtpMarkerBit = 0x80;
const string InterleavedTcpTransport = "RTP/AVP/TCP;unicast;interleaved=0-1";

if (args.Length is < 2 or > 3)
{
    Console.Error.WriteLine("usage: dotnet run rtsp-play.cs -- <rtsp-url> <output-file> [transport]");
    return 2;
}

string streamUrl = args[0];
string outputFile = args[1];
bool hasTransportArgument = args.Length == 3;
string transport = hasTransportArgument ? args[2] : InterleavedTcpTransport;

var sessionDescription = new MemoryStream();                 // DESCRIBE's body, the SDP
var mediaPayloads = new MemoryStream();                      // the RTP payloads, in order
int rtpPacketCount = 0;
int rtcpPacketCount = 0;
bool hasReceivedLastPacket = false;
CurlCode lastPerformResult = CurlCode.Ok;                    // the last curl_easy_perform's result

await using CurlLibrary library = CurlGlobal.Init();         // curl_global_init
using CurlEasy easy = library.EasyInit();                    // curl_easy_init
easy.SetOption(CurlOption.Url, streamUrl);
easy.SetOption(CurlOption.RtspStreamUri, streamUrl);
easy.SetOption(CurlOption.Writefunction, (WriteCallback)SaveSessionDescription);
easy.SetOption(CurlOption.Interleavefunction, (InterleaveCallback)ReceiveInterleavedFrame);

int status = SendRequest(RtspRequest.Describe);
if (status != StatusOk)
{
    return Refused("DESCRIBE", status);
}

Console.WriteLine($"DESCRIBE {status}: {FindMediaLine()}");

easy.SetOption(CurlOption.RtspTransport, transport);
status = SendRequest(RtspRequest.Setup);
if (status != StatusOk)
{
    return Refused("SETUP", status);
}

easy.GetInfo(CurlInfo.RtspSessionId, out object? sessionId); // libcurl sends it on every later request
Console.WriteLine($"SETUP {status}");
Console.Error.WriteLine($"session {sessionId}");

status = SendRequest(RtspRequest.Play);
if (status != StatusOk)
{
    return Refused("PLAY", status);
}

Console.WriteLine($"PLAY {status}");

// RECEIVE sends nothing; it reads the interleaved frames that follow PLAY's answer.
while (!hasReceivedLastPacket)
{
    status = SendRequest(RtspRequest.Receive);
    if (status == TransferFailed)
    {
        return ReportTransferFailure();
    }
}

status = SendRequest(RtspRequest.Teardown);
Console.WriteLine($"TEARDOWN {status}");
Console.WriteLine($"RTP packets: {rtpPacketCount} ({mediaPayloads.Length} bytes), RTCP packets: {rtcpPacketCount}");
File.WriteAllBytes(outputFile, mediaPayloads.ToArray());

if (status != StatusOk)
{
    return ExitCodeForRefusal;
}

return 0;

long SaveSessionDescription(ReadOnlySpan<byte> data)
{
    sessionDescription.Write(data);
    return data.Length;
}

// Each call is one whole interleaved frame: '$', the channel, a two-byte length, then the packet.
long ReceiveInterleavedFrame(ReadOnlySpan<byte> frame)
{
    byte channel = frame[1];
    if (channel != RtpChannel)                               // channel 1: RTCP
    {
        rtcpPacketCount++;
        return frame.Length;
    }

    ReadOnlySpan<byte> rtpPacket = frame[InterleavedFrameHeaderLength..];
    rtpPacketCount++;
    mediaPayloads.Write(rtpPacket[RtpHeaderLength..]);
    hasReceivedLastPacket = (rtpPacket[1] & RtpMarkerBit) != 0; // the marker bit ends the stream
    return frame.Length;
}

string FindMediaLine()
{
    string description = Encoding.UTF8.GetString(sessionDescription.ToArray());
    return description
        .Split("\r\n")
        .First(line => line.StartsWith("m="));
}

// One curl_easy_perform for one RTSP request: the status code, or TransferFailed.
int SendRequest(RtspRequest request)
{
    easy.SetOption(CurlOption.RtspRequest, request);
    lastPerformResult = easy.Perform();
    if (lastPerformResult != CurlCode.Ok)
    {
        return TransferFailed;
    }

    easy.GetInfo(CurlInfo.ResponseCode, out object? boxedResponseCode);
    long responseCode = (long)boxedResponseCode!;
    return (int)responseCode;
}

// An answer other than 200 ends the program as curl -f would.
int Refused(string method, int status)
{
    if (status == TransferFailed)
    {
        return ReportTransferFailure();
    }

    Console.WriteLine($"{method} {status}");
    return ExitCodeForRefusal;
}

int ReportTransferFailure()
{
    Console.Error.WriteLine($"curl error {(int)lastPerformResult} ({lastPerformResult}): {easy.ErrorText}");
    return (int)lastPerformResult;
}
