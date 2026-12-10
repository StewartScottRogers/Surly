// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// fetch.c, the classic libcurl easy-handle program, ported call for call to C# with Libcurl,
// the libcurl API for C#. Each line names the C call it stands for.
// Run: dotnet run fetch.cs -- <url>
#:package Surly.Libcurl@0.4.0-preview.16

using Curl.Api.Callbacks;
using Curl.Api.Codes;
using Libcurl.Easy;
using Libcurl.Global;
using Libcurl.Info;
using Libcurl.Misc.ErrorText;
using Libcurl.Options;

if (args.Length != 1)
{
    Console.Error.WriteLine("usage: dotnet run fetch.cs -- <url>");
    return 2;
}

string url = args[0];
Stream standardOutput = Console.OpenStandardOutput();

// static size_t write_cb(char *data, size_t size, size_t nmemb, void *userdata)
WriteCallback writeToStandardOutput = data =>
{
    standardOutput.Write(data);                                          // fwrite(data, size, nmemb, stdout)
    return data.Length;                                                  // return size * nmemb
};

await using CurlLibrary library = CurlGlobal.Init(CurlGlobalFlags.Default); // curl_global_init(CURL_GLOBAL_DEFAULT)
using CurlEasy easyHandle = library.EasyInit();                         // curl = curl_easy_init()
easyHandle.SetOption(CurlOption.Url, url);                               // curl_easy_setopt(curl, CURLOPT_URL, argv[1])
easyHandle.SetOption(CurlOption.Writefunction, writeToStandardOutput);   // curl_easy_setopt(curl, CURLOPT_WRITEFUNCTION, write_cb)
CurlCode result = easyHandle.Perform();                                  // res = curl_easy_perform(curl)

if (result != CurlCode.Ok)
{
    string errorText = CurlErrorText.Easy(result);                       // curl_easy_strerror(res)
    Console.Error.WriteLine($"curl_easy_perform() failed: {errorText}");
    return (int)result;                                                  // curl_easy_cleanup and curl_global_cleanup run here, as the usings end
}

easyHandle.GetInfo(CurlInfo.ResponseCode, out object? boxedResponseCode); // curl_easy_getinfo(curl, CURLINFO_RESPONSE_CODE, &response_code)
long responseCode = (long)boxedResponseCode!;
Console.Error.WriteLine($"response code {responseCode}");

return (int)result;                                                      // curl_easy_cleanup and curl_global_cleanup run here, as the usings end
