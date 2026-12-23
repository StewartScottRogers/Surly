// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test that runs a repository's .http file: read the requests with CurlRequest.FromHttpFile,
// send each to an in-process Surl.Api server, and fail on the first answer that is not a success.
// Run: dotnet run run-http-file.cs [-- FILE [ENVIRONMENT [drifted]]]
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string httpFile = args.Length > 0 ? args[0] : "requests.http";
string? environment = args.Length > 1 && args[1] != "none" ? args[1] : null;
bool hasDrifted = args.Length > 2 && args[2] == "drifted";

// The server: a folder per tenant, uploads on. A drifted API has lost the orders list.
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    AllowUploads = true,
    AllowPlaintextAuthentication = true,
    Accounts = { new SurlAccount("ci", "t0ken-123") },
};
options.Files["ci/orders.json"] = "[{\"id\":1},{\"id\":2}]\n"u8.ToArray();
options.Files["demo/orders.json"] = "[{\"id\":1}]\n"u8.ToArray();
if (hasDrifted)
{
    options.Files.Remove("ci/orders.json");
}

await using SurlServer server = await SurlServer.StartAsync(options);

// The file takes its port and its login from the process environment, as {{$processEnv NAME}}.
Environment.SetEnvironmentVariable("SURL_PORT", server.BoundUrl.Port.ToString());
Environment.SetEnvironmentVariable("API_CREDENTIALS", Convert.ToBase64String("ci:t0ken-123"u8));

// The same expander the curl command line uses reads the file; a file it refuses throws here.
IReadOnlyList<CurlRequest> requests;
try
{
    requests = CurlRequest.FromHttpFile(httpFile, environment);
}
catch (CurlException refused)
{
    Console.WriteLine($"file refused: {(int)refused.Code} {refused.Code}: {refused.Message}");
    return (int)refused.Code;
}

Console.WriteLine($"{requests.Count} request(s) in {httpFile}");

await using CurlClient client = CurlClient.Create();
foreach (CurlRequest request in requests)
{
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string text = await new StreamReader(body, Encoding.UTF8).ReadToEndAsync();
    Console.WriteLine($"{request.Method} {request.Url} -> {(int)response.StatusCode}");

    // A request the API no longer answers is the drift this test exists to catch.
    if ((int)response.StatusCode >= 400)
    {
        Console.WriteLine($"failed: {request.Method} {request.Url} answered {(int)response.StatusCode}");
        return 1;
    }

    Console.WriteLine(text.Length > 0 ? text.TrimEnd() : "(no body)");
}

return 0;
