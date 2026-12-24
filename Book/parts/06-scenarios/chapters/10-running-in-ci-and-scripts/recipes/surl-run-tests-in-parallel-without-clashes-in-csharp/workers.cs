// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Parallel test workers, each with its own in-process server on a free port and its own store:
// nothing is shared but the Surl.Api package.
// Run: dotnet run workers.cs [-- <count> [<worker whose tests use a wrong password>] | shared-directory | shared-port]
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Options.Authentication;
using Surl.Api;

if (args is ["shared-directory"] or ["shared-port"])
{
    return await ClashAsync(args[0]);
}

int workerCount = args.Length > 0 ? int.Parse(args[0]) : 4;
int workerWithWrongPassword = args.Length > 1 ? int.Parse(args[1]) : 0;

// All workers at once; each starts, tests and stops its own server.
IEnumerable<Task<WorkerResult>> runningWorkers = Enumerable
    .Range(1, workerCount)
    .Select(workerNumber => WorkerAsync(workerNumber, workerNumber == workerWithWrongPassword ? "wrong" : "s3cret"));
WorkerResult[] results = await Task.WhenAll(runningWorkers);
foreach (WorkerResult result in results)
{
    Console.WriteLine(result.Line);
}

int differentPorts = results
    .Select(result => result.Port)
    .Distinct()
    .Count();
Console.WriteLine($"ports: {differentPorts} different");

bool hasAnyWorkerFailed = results.Any(result => !result.HasPassed);
return hasAnyWorkerFailed ? 1 : 0;

// One worker: its own server, its own tests, its own stop.
static async Task<WorkerResult> WorkerAsync(int workerNumber, string password)
{
    var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, AllowUploads = true };
    options.Accounts.Add(new SurlAccount("tester", "s3cret"));
    options.Files["whoami.txt"] = Encoding.UTF8.GetBytes($"worker {workerNumber}\n");
    await using SurlServer server = await SurlServer.StartAsync(options);
    try
    {
        return await RunWorkerTestsAsync(workerNumber, password, server);
    }
    finally
    {
        await server.StopAsync();
    }
}

// The tests: upload a result under the name every worker uses, then read it and whoami.txt back.
static async Task<WorkerResult> RunWorkerTestsAsync(int workerNumber, string password, SurlServer server)
{
    await using CurlClient client = CurlClient.Create();
    var login = new CurlAuthenticationOptions
    {
        UserName = "tester",
        Password = password,
        HttpAuthentication = HttpAuthenticationMethods.Digest,
    };
    string url = server.BoundUrl.ToString();
    int port = server.BoundUrl.Port;

    int uploadStatus = await UploadAsync(client, $"{url}result.txt", login, $"result of worker {workerNumber}\n");
    if (uploadStatus != 201)
    {
        return new WorkerResult(workerNumber, port, HasPassed: false, $"worker {workerNumber} failed: upload answered {uploadStatus}");
    }

    string result = await GetAsync(client, $"{url}result.txt", login);
    string whoami = await GetAsync(client, $"{url}whoami.txt", login);

    // What this worker's server recorded, read from its own store.
    SurlFileContents stored = await server.Files.ReadAsync("/result.txt");
    string storedText = Encoding.UTF8.GetString(stored.Bytes.Span).TrimEnd();
    return new WorkerResult(workerNumber, port, HasPassed: true, $"worker {workerNumber}: {whoami}, {result}; stored {storedText}");
}

static async Task<int> UploadAsync(CurlClient client, string url, CurlAuthenticationOptions login, string text)
{
    var upload = new CurlRequest(HttpMethod.Put, url)
    {
        Authentication = login,
        Body = CurlContent.FromBytes(Encoding.UTF8.GetBytes(text)),
    };
    CurlResponse response = await client.SendAsync(upload, CancellationToken.None);
    await response.Body.DisposeAsync();
    return response.StatusCode;
}

static async Task<string> GetAsync(CurlClient client, string url, CurlAuthenticationOptions login)
{
    var request = new CurlRequest(HttpMethod.Get, url) { Authentication = login };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string text = await new StreamReader(body).ReadToEndAsync();
    return text.TrimEnd();
}

// What a worker meets when it shares a data directory or a fixed port with another.
static async Task<int> ClashAsync(string sharedResource)
{
    Directory.CreateDirectory("shared");
    var firstOptions = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, DataDirectory = "shared" };
    await using SurlServer first = await SurlServer.StartAsync(firstOptions);
    SurlServerOptions secondOptions = sharedResource == "shared-directory"
        ? new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, DataDirectory = "shared" }
        : new SurlServerOptions { ListenUrls = { $"http://127.0.0.1:{first.BoundUrl.Port}" } };
    try
    {
        await using SurlServer clashing = await SurlServer.StartAsync(secondOptions);
        Console.WriteLine("second server started");
        return 0;
    }
    catch (SurlServerStartException refused)
    {
        Console.WriteLine($"{sharedResource}: {refused.ExitCode} ({(int)refused.ExitCode})");
        return (int)refused.ExitCode;
    }
}

record WorkerResult(int Worker, int Port, bool HasPassed, string Line);
