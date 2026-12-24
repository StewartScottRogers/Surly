// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Asks Curl.Api to write C# for a request (curl's --csharp), then runs that C# against a Surl.Api server
// to check it gets what Curl.Api got.
// Run: dotnet run program.cs [-- post|standard-output]
//   (no argument) a GET: Curl.Api fetches the file and writes get.cs; the generated program fetches it again
//   post          a POST with a header and a body: both get the server's answer
//   standard-output  --csharp with - (standard output) is refused
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Diagnostics;
using System.Text.RegularExpressions;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "get";

// The folder the generated file is written to: --csharp takes a path, and a relative one is resolved here.
DirectoryInfo workFolder = Directory.CreateTempSubdirectory("code-generation-");
Directory.SetCurrentDirectory(workFolder.FullName);

try
{
    var serverOptions = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
    serverOptions.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
    await using SurlServer server = await SurlServer.StartAsync(serverOptions);
    string url = $"{server.BoundUrl}hello.txt";

    await using CurlClient client = CurlClient.Create();

    switch (scenario)
    {
        case "get":
            await CheckGeneratedCodeAsync(client, new CurlRequest(HttpMethod.Get, url), "get.cs");
            break;
        case "post":
            var post = new CurlRequest(HttpMethod.Post, url)
            {
                Headers = [new("X-Trace", "run-42")],
                Body = CurlContent.FromBytes("name=surly&size=16"u8.ToArray()),
            };
            await CheckGeneratedCodeAsync(client, post, "post.cs");
            break;
        case "standard-output":
            await PrintRefusalAsync(client, url);
            break;
    }

    return 0;
}
finally
{
    Directory.SetCurrentDirectory(Path.GetTempPath());
    workFolder.Delete(true);
}

// Sends the request with --csharp, then runs the file it wrote and prints both answers.
static async Task CheckGeneratedCodeAsync(CurlClient client, CurlRequest request, string generatedFile)
{
    CurlRequest withCodeGeneration = request with { ExtensionOptions = [new("csharp", generatedFile)] };
    CurlResponse response = await client.SendAsync(withCodeGeneration, CancellationToken.None);
    await using Stream body = response.Body;
    string answerToCurl = await new StreamReader(body).ReadToEndAsync();

    string generatedCode = await File.ReadAllTextAsync(generatedFile);
    string answerToGeneratedCode = await RunFileBasedAppAsync(generatedFile);

    Console.WriteLine($"curl.api: {answerToCurl.TrimEnd()}");
    Console.WriteLine($"generated code: {(generatedCode.Contains("HttpClient") ? "uses HttpClient" : "no HttpClient")}");
    Console.WriteLine($"generated method: {Regex.Match(generatedCode, "new HttpMethod\\(\"(\\w+)\"\\)").Groups[1].Value}");
    Console.WriteLine($"generated header: {generatedCode.Contains("TryAddWithoutValidation(\"X-Trace\", \"run-42\")")}");
    Console.WriteLine($"generated run: {answerToGeneratedCode.TrimEnd()}");
    Console.WriteLine($"same answer: {answerToCurl == answerToGeneratedCode}");
}

static async Task<string> RunFileBasedAppAsync(string file)
{
    var start = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true };
    start.ArgumentList.Add("run");
    start.ArgumentList.Add(file);
    using Process process = Process.Start(start)!;
    string output = await process.StandardOutput.ReadToEndAsync();
    await process.WaitForExitAsync();
    return output;
}

static async Task PrintRefusalAsync(CurlClient client, string url)
{
    var request = new CurlRequest(HttpMethod.Get, url) { ExtensionOptions = [new("csharp", "-")] };
    try
    {
        await client.SendAsync(request, CancellationToken.None);
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"standard-output: CurlException {(int)failure.Code} {failure.Code}");
    }
}
