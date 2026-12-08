// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// share.c, which fetches two URLs on two easy handles that share one connection cache and one
// cookie store through a share handle, ported call for call to C# with Libcurl. Each line names
// the C call it stands for. The first handle is given a session cookie, as after a login.
// Run: dotnet run share.cs -- <url1> <url2> [both|connect|none|cleanup-early]
//   both           share connections and cookies (the default)
//   connect        share connections only
//   none           no share handle attached
//   cleanup-early  as both, but call curl_share_cleanup while the handles are still attached
#:package Surly.Libcurl@0.4.0-preview.15

using Curl.Api.Callbacks;
using Curl.Api.Codes;
using Curl.Api.EngineContracts.Share;
using Libcurl.Easy;
using Libcurl.Global;
using Libcurl.Info;
using Libcurl.Misc.ErrorText;
using Libcurl.Options;
using Libcurl.Share;

if (args.Length < 2)
{
    Console.Error.WriteLine("usage: dotnet run share.cs -- <url1> <url2> [both|connect|none|cleanup-early]");
    return 2;
}

string mode = args.Length > 2 ? args[2] : "both";
bool isSharing = mode != "none";
bool isSharingCookies = mode is not ("none" or "connect");
bool shouldCleanUpEarly = mode == "cleanup-early";

await using CurlLibrary library = CurlGlobal.Init(CurlGlobalFlags.Default);  // curl_global_init(CURL_GLOBAL_DEFAULT)
CurlShare share = library.ShareInit();                                       // share = curl_share_init()
if (isSharing)
{
    share.SetOption(CurlShareOption.Share, CurlLockData.Connect);           // curl_share_setopt(share, CURLSHOPT_SHARE, CURL_LOCK_DATA_CONNECT)
}

if (isSharingCookies)
{
    share.SetOption(CurlShareOption.Share, CurlLockData.Cookie);            // curl_share_setopt(share, CURLSHOPT_SHARE, CURL_LOCK_DATA_COOKIE)
}

var handles = new List<CurlEasy>();
foreach (string url in args[..2])                                            // for(i = 0; i < 2; i++)
{
    handles.Add(OpenHandle(library, url, isSharing ? share : null));
}

// The session cookie, given to the first handle only, as its login would have set it.
handles[0].SetOption(CurlOption.Cookielist, "Set-Cookie: session=abc123; Domain=127.0.0.1; Path=/"); // CURLOPT_COOKIELIST

if (shouldCleanUpEarly)
{
    CurlShareCode earlyCleanupCode = share.Cleanup();                       // curl_share_cleanup(share), handles attached
    Console.WriteLine($"curl_share_cleanup: {(int)earlyCleanupCode} {earlyCleanupCode}: {CurlErrorText.Share(earlyCleanupCode)}");
}

int failedCount = 0;
for (int i = 0; i < handles.Count; i++)
{
    bool hasSucceeded = FetchAndReport(handles[i], handleNumber: i + 1);
    if (!hasSucceeded)
    {
        failedCount++;
    }
}

foreach (CurlEasy easy in handles)
{
    if (isSharing)
    {
        easy.SetOption(CurlOption.Share, null!);                             // curl_easy_setopt(easy[i], CURLOPT_SHARE, NULL)
    }

    easy.Dispose();                                                          // curl_easy_cleanup(easy[i])
}

CurlShareCode finalCleanupCode = share.Cleanup();                            // curl_share_cleanup(share)
if (shouldCleanUpEarly)
{
    Console.WriteLine($"curl_share_cleanup after detaching: {(int)finalCleanupCode} {finalCleanupCode}");
}

bool hasAnyFailed = failedCount > 0;
return hasAnyFailed ? 1 : 0;

static CurlEasy OpenHandle(CurlLibrary library, string url, CurlShare? share)
{
    CurlEasy easy = library.EasyInit();                                      // easy[i] = curl_easy_init()
    WriteCallback discard = data => data.Length;                             // static size_t discard(...): return size * nmemb
    easy.SetOption(CurlOption.Url, url);                                    // curl_easy_setopt(easy[i], CURLOPT_URL, argv[i + 1])
    easy.SetOption(CurlOption.Writefunction, discard);                       // CURLOPT_WRITEFUNCTION, discard
    easy.SetOption(CurlOption.Cookiefile, "");                               // CURLOPT_COOKIEFILE, "": turn the cookie engine on
    if (share is not null)
    {
        easy.SetOption(CurlOption.Share, share);                             // curl_easy_setopt(easy[i], CURLOPT_SHARE, share)
    }

    return easy;
}

static bool FetchAndReport(CurlEasy easy, int handleNumber)
{
    CurlCode result = easy.Perform();                                        // res = curl_easy_perform(easy[i])
    easy.GetInfo(CurlInfo.ResponseCode, out long responseCode);              // CURLINFO_RESPONSE_CODE
    easy.GetInfo(CurlInfo.NumConnects, out long newConnections);             // CURLINFO_NUM_CONNECTS

    bool hasSucceeded = result == CurlCode.Ok;
    string outcome = hasSucceeded ? responseCode.ToString() : result.ToString();
    Console.WriteLine($"handle {handleNumber}: {outcome}, new connections {newConnections}");
    return hasSucceeded;
}
