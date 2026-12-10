// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// urls.c, which parses, joins and builds URLs with libcurl's URL API (curl_url_set, curl_url_get)
// and fetches a built one through CURLOPT_CURLU, ported call for call to C# with Libcurl.
// Run: dotnet run urls.cs -- parse <url>
//      dotnet run urls.cs -- join <base> <relative>
//      dotnet run urls.cs -- build <host> <port> <path> [<query>...]
#:package Surly.Libcurl@0.4.0-preview.16

using Curl.Api.Callbacks;
using Curl.Api.Codes;
using Curl.Api.EngineContracts.Url;
using Libcurl.Easy;
using Libcurl.Global;
using Libcurl.Info;
using Libcurl.Misc.ErrorText;
using Libcurl.Options;
using Libcurl.Url;

if (args.Length < 2)
{
    Console.Error.WriteLine("usage: dotnet run urls.cs -- parse <url> | join <base> <relative> | build <host> <port> <path> [<query>...]");
    return 2;
}

await using CurlLibrary library = CurlGlobal.Init(CurlGlobalFlags.Default); // curl_global_init(CURL_GLOBAL_DEFAULT)
using CurlUrlHandle urlHandle = library.UrlInit();                      // h = curl_url()

string command = args[0];
int exitCode = command switch
{
    "parse" => ParseUrl(urlHandle, args[1]),
    "join" => JoinUrls(urlHandle, args[1], args[2]),
    "build" => BuildAndFetchUrl(library, urlHandle, args[1], args[2], args[3], args[4..]),
    _ => ReportUnknownCommand(command),
};
return exitCode;                                                         // curl_url_cleanup and curl_global_cleanup run as the usings end

static int ParseUrl(CurlUrlHandle urlHandle, string url)
{
    CurlUrlCode setCode = urlHandle.Set(CurlUrlPart.Url, url, CurlUrlFlags.None); // curl_url_set(h, CURLUPART_URL, argv[2], 0)
    if (setCode != CurlUrlCode.Ok)
    {
        return Fail("curl_url_set", setCode);
    }

    CurlUrlPart[] partsToShow = [CurlUrlPart.Scheme, CurlUrlPart.Host, CurlUrlPart.Port, CurlUrlPart.Path, CurlUrlPart.Query];
    foreach (CurlUrlPart part in partsToShow)
    {
        Console.WriteLine(DescribePart(urlHandle, part));
    }

    urlHandle.Get(CurlUrlPart.Port, CurlUrlFlags.DefaultPort, out string? portOrDefault); // curl_url_get(h, CURLUPART_PORT, &port, CURLU_DEFAULT_PORT)
    Console.WriteLine($"Port with CURLU_DEFAULT_PORT: {portOrDefault}");
    return 0;
}

static string DescribePart(CurlUrlHandle urlHandle, CurlUrlPart part)
{
    CurlUrlCode getCode = urlHandle.Get(part, CurlUrlFlags.None, out string? value); // curl_url_get(h, part, &value, 0)
    if (getCode != CurlUrlCode.Ok)
    {
        return $"{part}: ({(int)getCode}) {CurlUrlHandle.ErrorText(getCode)}";
    }

    return $"{part}: {value}";
}

static int JoinUrls(CurlUrlHandle urlHandle, string baseUrl, string relativeUrl)
{
    CurlUrlCode baseCode = urlHandle.Set(CurlUrlPart.Url, baseUrl, CurlUrlFlags.None); // curl_url_set(h, CURLUPART_URL, base, 0)
    if (baseCode != CurlUrlCode.Ok)
    {
        return Fail("curl_url_set", baseCode);
    }

    // curl_url_set(h, CURLUPART_URL, relative, 0): resolved against the URL already set
    CurlUrlCode relativeCode = urlHandle.Set(CurlUrlPart.Url, relativeUrl, CurlUrlFlags.None);
    if (relativeCode != CurlUrlCode.Ok)
    {
        return Fail("curl_url_set", relativeCode);
    }

    urlHandle.Get(CurlUrlPart.Url, CurlUrlFlags.None, out string? joinedUrl); // curl_url_get(h, CURLUPART_URL, &url, 0)
    Console.WriteLine(joinedUrl);
    return 0;
}

static int BuildAndFetchUrl(CurlLibrary library, CurlUrlHandle urlHandle, string host, string port, string path, string[] queries)
{
    urlHandle.Set(CurlUrlPart.Scheme, "http", CurlUrlFlags.None);       // curl_url_set(h, CURLUPART_SCHEME, "http", 0)
    urlHandle.Set(CurlUrlPart.Host, host, CurlUrlFlags.None);           // curl_url_set(h, CURLUPART_HOST, argv[2], 0)
    CurlUrlCode portCode = urlHandle.Set(CurlUrlPart.Port, port, CurlUrlFlags.None); // curl_url_set(h, CURLUPART_PORT, argv[3], 0)
    if (portCode != CurlUrlCode.Ok)
    {
        return Fail("curl_url_set", portCode);
    }

    urlHandle.Set(CurlUrlPart.Path, path, CurlUrlFlags.UrlEncode);      // curl_url_set(h, CURLUPART_PATH, argv[4], CURLU_URLENCODE)
    foreach (string query in queries)
    {
        urlHandle.Set(CurlUrlPart.Query, query, CurlUrlFlags.AppendQuery | CurlUrlFlags.UrlEncode); // CURLU_APPENDQUERY | CURLU_URLENCODE
    }

    urlHandle.Get(CurlUrlPart.Url, CurlUrlFlags.None, out string? builtUrl); // curl_url_get(h, CURLUPART_URL, &url, 0)
    Console.WriteLine(builtUrl);
    return FetchParsedUrl(library, urlHandle);
}

// CURLOPT_CURLU hands the easy handle the parsed URL, not a string.
static int FetchParsedUrl(CurlLibrary library, CurlUrlHandle urlHandle)
{
    using CurlEasy curl = library.EasyInit();                           // curl = curl_easy_init()
    Stream standardOutput = Console.OpenStandardOutput();
    WriteCallback copyToStandardOutput = data =>
    {
        standardOutput.Write(data);                                     // fwrite(data, size, nmemb, stdout)
        return data.Length;
    };
    curl.SetOption(CurlOption.Curlu, urlHandle);                        // curl_easy_setopt(curl, CURLOPT_CURLU, h)
    curl.SetOption(CurlOption.Writefunction, copyToStandardOutput);     // curl_easy_setopt(curl, CURLOPT_WRITEFUNCTION, write_cb)

    CurlCode result = curl.Perform();                                   // res = curl_easy_perform(curl)
    if (result != CurlCode.Ok)
    {
        Console.Error.WriteLine($"curl_easy_perform() failed: {CurlErrorText.Easy(result)}");
        return (int)result;
    }

    curl.GetInfo(CurlInfo.ResponseCode, out long responseCode);         // curl_easy_getinfo(curl, CURLINFO_RESPONSE_CODE, &code)
    Console.WriteLine($"response code {responseCode}");
    return 0;
}

static int ReportUnknownCommand(string command)
{
    Console.Error.WriteLine($"unknown command {command}");
    return 2;
}

// fprintf(stderr, "%s: (%d) %s\n", call, (int)uc, curl_url_strerror(uc)); return 1;
static int Fail(string call, CurlUrlCode urlCode)
{
    Console.Error.WriteLine($"{call}: ({(int)urlCode}) {CurlUrlHandle.ErrorText(urlCode)}");
    return 1;
}
