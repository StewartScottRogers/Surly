// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of an upload pipeline: the report goes over FTP to an inbox, over HTTPS to staging, then into
// an S3 bucket. The in-process server cuts the S3 step's connection once; the pipeline runs that step
// again and does not repeat the first two. server.pem and server.key are in the folder.
// Run: dotnet run program.cs [-- <case>]
//   (none)   the pipeline with one more try for a failed step (the default)
//   stop     the pipeline as first written, which stops at the first failure
//   events   the default run, then the server's fault events
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "resume";
bool shouldStopAtFirstFailure = scenario == "stop";
byte[] report = "region,total\r\nnorth,1200\r\nsouth,950\r\n"u8.ToArray();
byte[] yesterdaysReport = "region,total\r\nnorth,1180\r\nsouth,940\r\n"u8.ToArray();
const string ReportName = "2026-11-24.csv";

await using SurlServer server = await StartTheServerAsync();
await using CurlClient client = CurlClient.Create();
var trustTheServer = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = File.ReadAllBytes("server.pem") },
};
var jobLogin = new CurlAuthenticationOptions { UserName = "nightly", Password = "s3cret" };

// The pipeline's three steps, in order; each returns what its server answered.
var steps = new List<(string Name, Func<Task<string>> Run)>
{
    ("ftps", UploadToTheInboxAsync),
    ("https", UploadToStagingAsync),
    ("s3", UploadToTheArchiveAsync),
};

int exitCode = await RunThePipelineAsync();
PrintTheExchanges();
await PrintTheArchivedCopyAsync();

if (scenario == "events")
{
    PrintTheFaultEvents();
}

return exitCode;

// One server for the three services, over one store: FTP over TLS, HTTPS and S3, the job's login and
// its key pair, uploads on, and yesterday's report in each folder. It cuts one S3 answer after 1 byte.
async Task<SurlServer> StartTheServerAsync()
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "ftps://127.0.0.1:0", "https://127.0.0.1:0", "s3://127.0.0.1:0" },
        CertificateFile = "server.pem",
        KeyFile = "server.key",
        Accounts = { new SurlAccount("nightly", "s3cret"), new SurlAccount("AKIAIOSFODNN7EXAMPLE", "s3cret") },
        AllowUploads = true,
        RecordExchanges = true,
    };
    foreach (string folder in new[] { "inbox", "staging", "archive" })
    {
        options.Files[$"{folder}/2026-11-23.csv"] = yesterdaysReport;
    }

    SurlFault cutOneS3Answer = SurlFault.DropConnection() with
    {
        Scheme = "s3",
        AfterBytes = 1,
        Close = FaultClose.Graceful,
        Times = 1,
    };
    options.Faults.Add(cutOneS3Answer);
    return await SurlServer.StartAsync(options);
}

async Task<string> UploadToTheInboxAsync() =>
    await PutAsync(new CurlRequest(HttpMethod.Put, $"{server.BoundUrls[0]}inbox/{ReportName}")
    {
        Tls = trustTheServer,
        Authentication = jobLogin,
        Body = report,
    });

async Task<string> UploadToStagingAsync() =>
    await PutAsync(new CurlRequest(HttpMethod.Put, $"{server.BoundUrls[1]}staging/{ReportName}")
    {
        Tls = trustTheServer,
        Authentication = jobLogin,
        Body = report,
    });

async Task<string> UploadToTheArchiveAsync() =>
    await PutAsync(new CurlRequest(HttpMethod.Put, $"s3://archive/{ReportName}")
    {
        Network = new CurlNetworkOptions { ConnectTo = [$"::127.0.0.1:{server.BoundUrls[2].Port}"] },
        Tls = trustTheServer,
        Authentication = new CurlAuthenticationOptions { UserName = "AKIAIOSFODNN7EXAMPLE", Password = "s3cret" },
        Body = report,
    });

// Run the steps in order. A failed step is run once more, alone, when the pipeline allows it;
// the steps before it are done and stay done.
async Task<int> RunThePipelineAsync()
{
    foreach ((string name, Func<Task<string>> run) in steps)
    {
        try
        {
            Console.WriteLine($"{name}: {await run()}");
        }
        catch (CurlException failure) when (shouldStopAtFirstFailure)
        {
            Console.WriteLine($"{name}: {failure.Code}, the pipeline stops");
            return 1;
        }
        catch (CurlException failure)
        {
            Console.WriteLine($"{name}: {failure.Code}, trying this step again");
            Console.WriteLine($"{name}: {await run()}");
        }
    }

    return 0;
}

// What the server recorded: one exchange per connection, by scheme.
void PrintTheExchanges()
{
    Console.WriteLine($"exchanges: {CountExchanges("ftps")}, {CountExchanges("https")}, {CountExchanges("s3")}");
}

string CountExchanges(string scheme)
{
    int count = server.Exchanges.Count(exchange => exchange.Scheme == scheme);
    return $"{scheme} {count}";
}

// The archive's copy, read from the server's store.
async Task PrintTheArchivedCopyAsync()
{
    SurlFileContents archivedFile = await server.Files.ReadAsync($"/archive/{ReportName}");
    byte[] archivedBytes = archivedFile.Bytes.ToArray();
    bool isIdenticalToReport = archivedBytes.AsSpan().SequenceEqual(report);
    string comparison = isIdenticalToReport ? "identical to the report" : "DIFFERENT from the report";
    Console.WriteLine($"archive: {archivedBytes.Length} bytes, {comparison}");
}

void PrintTheFaultEvents()
{
    var faultsApplied = new SurlEventQuery { Kind = SurlEventKind.FaultApplied };
    IEnumerable<FaultAppliedEvent> appliedFaults = server.FindEvents(faultsApplied).Cast<FaultAppliedEvent>();
    foreach (FaultAppliedEvent applied in appliedFaults)
    {
        string scheme = server.Exchanges.Single(exchange => exchange.ExchangeId == applied.ExchangeId).Scheme;
        Console.WriteLine($"fault {applied.RuleId}: {applied.Kind}, exchange of {scheme}");
    }
}

// One upload; the last reply code, 226 for FTP.
async Task<string> PutAsync(CurlRequest request)
{
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await response.Body.DisposeAsync();
    return response.StatusCode.ToString();
}
