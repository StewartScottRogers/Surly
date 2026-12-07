// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// multi.c, which downloads every URL on its command line at once on one multi handle and reports
// each result as it finishes, ported call for call to C# with Libcurl. Each line names the C call it stands for.
// Run: dotnet run multi.cs -- <url>...
#:package Surly.Libcurl@0.4.0-preview.13

using System.Diagnostics;
using Curl.Api.Callbacks;
using Curl.Api.Codes;
using Curl.Api.EngineContracts.Multi;
using Libcurl.Easy;
using Libcurl.Global;
using Libcurl.Info;
using Libcurl.Misc.ErrorText;
using Libcurl.Multi;
using Libcurl.Options;

if (args.Length < 1)
{
    Console.Error.WriteLine("usage: dotnet run multi.cs -- <url>...");
    return 2;
}

await using CurlLibrary library = CurlGlobal.Init(CurlGlobalFlags.Default); // curl_global_init(CURL_GLOBAL_DEFAULT)
await using CurlMulti multi = library.MultiInit();                      // multi = curl_multi_init()

var bytesReceivedByTransfer = new Dictionary<CurlEasy, long>();
foreach (string url in args)                                             // for(i = 1; i < argc; i++)
{
    AddTransfer(library, multi, url, bytesReceivedByTransfer);
}

Stopwatch clock = Stopwatch.StartNew();
int failedCount = 0;
int runningCount;
do
{
    CurlMultiCode multiCode;
    (multiCode, runningCount) = await DriveTransfersAsync(multi);
    if (multiCode != CurlMultiCode.Ok)
    {
        Console.Error.WriteLine($"curl_multi failed: {CurlErrorText.Multi(multiCode)}"); // curl_multi_strerror(mc)
        return 1;
    }

    failedCount += ReportFinishedTransfers(multi, bytesReceivedByTransfer);
}
while (runningCount > 0);

Console.WriteLine($"all done in {clock.Elapsed.TotalSeconds:F1} s, {failedCount} failed");
return failedCount;                                                      // curl_multi_cleanup and curl_global_cleanup run as the usings end

static void AddTransfer(CurlLibrary library, CurlMulti multi, string url, Dictionary<CurlEasy, long> bytesReceivedByTransfer)
{
    CurlEasy easy = library.EasyInit();                                  // easy[i] = curl_easy_init()
    bytesReceivedByTransfer[easy] = 0;
    // static size_t count(char *data, size_t size, size_t nmemb, void *userdata): add to *(curl_off_t *)userdata
    WriteCallback count = data =>
    {
        bytesReceivedByTransfer[easy] += data.Length;
        return data.Length;
    };
    easy.SetOption(CurlOption.Url, url);                                 // curl_easy_setopt(easy[i], CURLOPT_URL, argv[i])
    easy.SetOption(CurlOption.Writefunction, count);                     // CURLOPT_WRITEFUNCTION, count (CURLOPT_WRITEDATA, &sizes[i])
    multi.AddHandle(easy);                                               // curl_multi_add_handle(multi, easy[i])
}

// One turn of the loop: move every transfer on, then wait up to a second for one of them to have work.
static async Task<(CurlMultiCode MultiCode, int RunningCount)> DriveTransfersAsync(CurlMulti multi)
{
    (CurlMultiCode multiCode, int runningCount) = await multi.PerformAsync(CancellationToken.None); // mc = curl_multi_perform(multi, &running)
    bool shouldWait = multiCode == CurlMultiCode.Ok && runningCount > 0;
    if (shouldWait)
    {
        (multiCode, _) = await multi.PollAsync(Memory<CurlWaitSocket>.Empty, 1000, CancellationToken.None); // curl_multi_poll(multi, NULL, 0, 1000, NULL)
    }

    return (multiCode, runningCount);
}

// while((msg = curl_multi_info_read(multi, &left))): returns how many of the finished transfers failed
static int ReportFinishedTransfers(CurlMulti multi, Dictionary<CurlEasy, long> bytesReceivedByTransfer)
{
    int failedCount = 0;
    for (CurlMessage? message = multi.InfoRead(out _); message is not null; message = multi.InfoRead(out _))
    {
        bool isTransferDone = message.Type == CurlMultiMessageType.Done; // if(msg->msg == CURLMSG_DONE)
        if (!isTransferDone)
        {
            continue;
        }

        bool hasSucceeded = ReportTransfer(message, bytesReceivedByTransfer);
        if (!hasSucceeded)
        {
            failedCount++;
        }

        multi.RemoveHandle(message.Easy);                                // curl_multi_remove_handle(multi, easy)
        message.Easy.Dispose();                                          // curl_easy_cleanup(easy)
    }

    return failedCount;
}

static bool ReportTransfer(CurlMessage message, Dictionary<CurlEasy, long> bytesReceivedByTransfer)
{
    CurlEasy easy = message.Easy;                                        // msg->easy_handle
    easy.GetInfo(CurlInfo.EffectiveUrl, out string? effectiveUrl);       // CURLINFO_EFFECTIVE_URL
    easy.GetInfo(CurlInfo.ResponseCode, out long responseCode);          // CURLINFO_RESPONSE_CODE
    string path = new Uri(effectiveUrl!).AbsolutePath;
    if (message.Result != CurlCode.Ok)                                   // msg->data.result
    {
        Console.WriteLine($"{path} failed: {(int)message.Result} {CurlErrorText.Easy(message.Result)}"); // curl_easy_strerror
        return false;
    }

    Console.WriteLine($"{path} {responseCode} {bytesReceivedByTransfer[easy]} bytes");
    return true;
}
