// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// fetch.c, which downloads one file over FTP and gives up from its progress callback when the
// download takes longer than a time limit, ported call for call to C# with Libcurl.
// Each line names the C call it stands for.
// Run: dotnet run fetch.cs -- <url> <seconds> [quiet]
#:package Surly.Libcurl@0.4.0-preview.16

using System.Diagnostics;
using Curl.Api.Callbacks;
using Curl.Api.Codes;
using Libcurl.Easy;
using Libcurl.Global;
using Libcurl.Misc.ErrorText;
using Libcurl.Options;

if (args.Length < 2)
{
    Console.Error.WriteLine("usage: dotnet run fetch.cs -- <url> <seconds> [quiet]");
    return 2;
}

string url = args[0];
long timeLimitSeconds = long.Parse(args[1]);                            // long limit = atol(argv[2]): 0 is no limit
bool isQuiet = args.Length > 2 && args[2] == "quiet";                    // "quiet" leaves CURLOPT_NOPROGRESS at its default, 1
long bytesReceived = 0;
long progressCallCount = 0;
var downloadClock = new Stopwatch();                                     // time_t start

await using CurlLibrary library = CurlGlobal.Init(CurlGlobalFlags.Default); // curl_global_init(CURL_GLOBAL_DEFAULT)
using CurlEasy curl = library.EasyInit();                               // curl = curl_easy_init()

// static size_t write_cb(char *data, size_t size, size_t nmemb, void *userdata): count and drop
WriteCallback countAndDrop = data =>
{
    bytesReceived += data.Length;
    return data.Length;
};

// static int xferinfo(void *p, curl_off_t dltotal, curl_off_t dlnow, curl_off_t ultotal, curl_off_t ulnow)
TransferInfoCallback giveUpWhenTooSlow = (downloadTotal, downloadedNow, uploadTotal, uploadedNow) =>
{
    progressCallCount++;
    long elapsedSeconds = (long)downloadClock.Elapsed.TotalSeconds;     // time_t elapsed = time(NULL) - start

    bool hasTimeLimit = timeLimitSeconds > 0;
    bool isOverTimeLimit = elapsedSeconds > timeLimitSeconds;
    bool isDownloadUnfinished = downloadTotal == 0 || downloadedNow < downloadTotal;
    if (hasTimeLimit && isOverTimeLimit && isDownloadUnfinished)
    {
        Console.WriteLine($"giving up after {elapsedSeconds} s with {downloadedNow} of {downloadTotal} bytes"); // printf(...)
        return 1;                                                        // non-zero: abort the transfer
    }

    return 0;
};

curl.SetOption(CurlOption.Url, url);                                     // curl_easy_setopt(curl, CURLOPT_URL, argv[1])
curl.SetOption(CurlOption.Writefunction, countAndDrop);                  // CURLOPT_WRITEFUNCTION, write_cb
curl.SetOption(CurlOption.Xferinfofunction, giveUpWhenTooSlow);          // CURLOPT_XFERINFOFUNCTION, xferinfo
if (!isQuiet)
{
    curl.SetOption(CurlOption.Noprogress, 0L);                           // CURLOPT_NOPROGRESS, 0L: call xferinfo
}

downloadClock.Start();                                                   // start = time(NULL)
CurlCode result = curl.Perform();                                        // res = curl_easy_perform(curl)
if (result == CurlCode.Ok)
{
    Console.WriteLine($"received {bytesReceived} bytes");
}
else
{
    // fprintf(stderr, "curl_easy_perform() failed: %s\n", curl_easy_strerror(res))
    Console.Error.WriteLine($"curl_easy_perform() failed: {CurlErrorText.Easy(result)}");
}

bool wasProgressCallbackCalled = progressCallCount > 0;
string progressReport = wasProgressCallbackCalled ? "progress callback called" : "progress callback never called";
Console.WriteLine(progressReport);
return (int)result;                                                      // curl_easy_cleanup and curl_global_cleanup run as the usings end
