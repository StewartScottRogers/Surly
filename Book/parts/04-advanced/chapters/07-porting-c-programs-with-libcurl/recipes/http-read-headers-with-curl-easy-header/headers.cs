// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// headers.c, which fetches a URL and then reads the response headers with libcurl's header API,
// ported call for call to C# with Libcurl. Each line names the C call it stands for.
// Run: dotnet run headers.cs -- <url> <header name>...
#:package Surly.Libcurl@0.4.0-preview.19

using Curl.Api.Callbacks;
using Curl.Api.Codes;
using Curl.Api.EngineContracts.Headers;
using Libcurl.Easy;
using Libcurl.Global;
using Libcurl.Headers;
using Libcurl.Misc.ErrorText;
using Libcurl.Options;

if (args.Length < 1)
{
    Console.Error.WriteLine("usage: dotnet run headers.cs -- <url> <header name>...");
    return 2;
}

string url = args[0];
string[] headerNamesToRead = args[1..];
WriteCallback discard = data => data.Length;                             // the body is not wanted

await using CurlLibrary library = CurlGlobal.Init(CurlGlobalFlags.Default); // curl_global_init(CURL_GLOBAL_DEFAULT)
using CurlEasy curl = library.EasyInit();                               // curl = curl_easy_init()

// Before any transfer there are no headers to ask about.
CurlHeaderCode beforePerformCode = CurlEasyHeaders.Header(curl, "Content-Type", 0, CurlHeaderOrigin.Header, -1, out _);
Console.WriteLine($"before perform: {(int)beforePerformCode} {beforePerformCode}");

curl.SetOption(CurlOption.Url, url);                                     // curl_easy_setopt(curl, CURLOPT_URL, argv[1])
curl.SetOption(CurlOption.Writefunction, discard);                       // curl_easy_setopt(curl, CURLOPT_WRITEFUNCTION, discard)
CurlCode result = curl.Perform();                                        // res = curl_easy_perform(curl)
if (result != CurlCode.Ok)
{
    Console.Error.WriteLine($"curl_easy_perform() failed: {CurlErrorText.Easy(result)}"); // curl_easy_strerror(res)
    return (int)result;
}

foreach (string headerName in headerNamesToRead)
{
    Console.WriteLine(DescribeHeader(curl, headerName));
}

// A second Server header, and a request this handle never made.
CurlHeaderCode secondServerCode = CurlEasyHeaders.Header(curl, "Server", 1, CurlHeaderOrigin.Header, -1, out _);   // CURLHE_BADINDEX
Console.WriteLine($"Server index 1: {(int)secondServerCode} {secondServerCode}");
CurlHeaderCode unmadeRequestCode = CurlEasyHeaders.Header(curl, "Server", 0, CurlHeaderOrigin.Header, 5, out _);   // CURLHE_NOREQUEST
Console.WriteLine($"Server request 5: {(int)unmadeRequestCode} {unmadeRequestCode}");

// Every header, in the order they came: while((h = curl_easy_nextheader(curl, CURLH_HEADER, -1, prev))) ...
CurlHeader? header = CurlEasyHeaders.NextHeader(curl, CurlHeaderOrigin.Header, -1, null!); // prev is NULL: start at the first
while (header is not null)
{
    Console.WriteLine(DescribeWalkedHeader(header));
    header = CurlEasyHeaders.NextHeader(curl, CurlHeaderOrigin.Header, -1, header);
}

return 0;                                                                // curl_easy_cleanup and curl_global_cleanup run as the usings end

// curl_easy_header(curl, name, 0, CURLH_HEADER, -1, &h)
static string DescribeHeader(CurlEasy curl, string headerName)
{
    CurlHeaderCode headerCode = CurlEasyHeaders.Header(curl, headerName, 0, CurlHeaderOrigin.Header, -1, out CurlHeader? header);
    if (headerCode != CurlHeaderCode.Ok)
    {
        return $"{headerName}: {(int)headerCode} {headerCode}";          // CURLHE_MISSING and the rest
    }

    return $"{headerName}: {header!.Name}: {header.Value} (amount {header.Amount}, index {header.Index})"; // printf("%s: %s\n", h->name, h->value)
}

// Date, ETag and Last-Modified change from run to run, so the walk prints only their names.
static string DescribeWalkedHeader(CurlHeader header)
{
    bool doesChangeFromRunToRun = header.Name is "Date" or "ETag" or "Last-Modified";
    if (doesChangeFromRunToRun)
    {
        return $"walk: {header.Name}";
    }

    return $"walk: {header.Name}: {header.Value}";
}
